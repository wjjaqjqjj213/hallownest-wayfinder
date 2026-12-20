using System;
using System.Collections.Generic;

namespace HallownestWayfinder
{
    /// <summary>
    /// Pure v3.4.4 scheduling layer: independent per-goal evaluation,
    /// six-state classification, group organization and stable stage ordering.
    /// It does not read or write progress, HUD state or navigation state.
    /// </summary>
    public static class GoalScheduler
    {
        private static readonly HashSet<string> ScheduledRouteIds =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "story_guide",
                "story_guide_optional"
            };

        public static bool CanSchedule(string? routeId) =>
            !string.IsNullOrEmpty(routeId) && ScheduledRouteIds.Contains(routeId!);

        public static ScheduleResult Schedule(RoutePlan route, IGameState state)
        {
            if (route == null) throw new ArgumentNullException(nameof(route));
            if (!CanSchedule(route.Id))
                throw new ArgumentException(
                    "Only v3.4.4 story_guide routes may enter GoalScheduler: " +
                    (route.Id ?? "<null>"), nameof(route));
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (route.Steps == null)
                throw new InvalidOperationException(
                    "Route '" + route.Id + "' has no steps collection.");

            List<GoalEvaluation> evaluations =
                new List<GoalEvaluation>(route.Steps.Count);
            for (int index = 0; index < route.Steps.Count; index++)
            {
                RouteStep step = route.Steps[index];
                if (step == null)
                    throw new InvalidOperationException(
                        "Route '" + route.Id + "' contains a null step at index " + index + ".");
                evaluations.Add(EvaluateStep(step, state));
            }

            int currentStage = ComputeCurrentStage(evaluations);
            IReadOnlyList<GoalEvaluation> ordered = Order(evaluations, currentStage);
            IReadOnlyList<GoalGroup> groups = BuildGroups(ordered);
            return new ScheduleResult
            {
                RouteId = route.Id,
                Goals = ordered,
                Groups = groups,
                CurrentStage = currentStage
            };
        }

        /// <summary>
        /// Orders evaluations by six-state priority, then within each state by
        /// |Stage - currentStage| ascending, Stage ascending and original order.
        /// Goals without explicit stage metadata sort after staged goals in the
        /// same state while keeping their original relative order.
        /// Never filters goals.
        /// </summary>
        public static IReadOnlyList<GoalEvaluation> Order(
            IReadOnlyList<GoalEvaluation> goals, int currentStage)
        {
            if (goals == null) throw new ArgumentNullException(nameof(goals));
            if (goals.Count == 0) return Array.Empty<GoalEvaluation>();

            List<IndexedGoal> indexed = new List<IndexedGoal>(goals.Count);
            for (int index = 0; index < goals.Count; index++)
            {
                GoalEvaluation goal = goals[index];
                if (goal == null)
                    throw new ArgumentException(
                        "Goals cannot contain null entries.", nameof(goals));
                indexed.Add(new IndexedGoal(goal, index));
            }

            indexed.Sort((left, right) => Compare(left, right, currentStage));
            GoalEvaluation[] ordered = new GoalEvaluation[indexed.Count];
            for (int index = 0; index < indexed.Count; index++)
                ordered[index] = indexed[index].Goal;
            return ordered;
        }

        private static GoalEvaluation EvaluateStep(RouteStep step, IGameState state)
        {
            List<ConditionDiagnostic> completionDiagnostics =
                new List<ConditionDiagnostic>();
            List<ConditionDiagnostic> markerDiagnostics = new List<ConditionDiagnostic>();

            bool completed = IsCompletionSatisfied(
                step, state, completionDiagnostics);
            bool superseded = AnyMarkerMatches(
                step.SupersededBy, state, markerDiagnostics);
            bool deprioritized = AnyMarkerMatches(
                step.DeprioritizedBy, state, markerDiagnostics);

            ConditionEvaluationResult prerequisites =
                ConditionSetEvaluator.Evaluate(step.Prerequisites, state);
            ConditionEvaluationResult reachability =
                ConditionSetEvaluator.Evaluate(step.Reachability, state);
            ConditionEvaluationResult activation =
                ConditionSetEvaluator.Evaluate(step.ActivationRequirements, state);

            GoalState goalState;
            if (completed)
                goalState = GoalState.Completed;
            else if (superseded)
                goalState = GoalState.Superseded;
            else if (!prerequisites.IsSatisfied)
                goalState = GoalState.Blocked;
            else if (!reachability.IsSatisfied || !activation.IsSatisfied)
                goalState = GoalState.ReachableMismatch;
            else if (deprioritized)
                goalState = GoalState.Deprioritized;
            else
                goalState = GoalState.Available;

            return new GoalEvaluation
            {
                StepId = step.Id ?? string.Empty,
                Kind = step.Kind,
                Group = step.Group,
                Stage = step.Stage,
                HasStage = true,
                State = goalState,
                Prerequisites = prerequisites,
                Reachability = reachability,
                ActivationRequirements = activation,
                CompletionDiagnostics = completionDiagnostics,
                MarkerDiagnostics = markerDiagnostics
            };
        }

        private static bool IsCompletionSatisfied(RouteStep step,
            IGameState state, List<ConditionDiagnostic> diagnostics)
        {
            try
            {
                return step.IsComplete(state);
            }
            catch (Exception exception)
            {
                diagnostics.Add(new ConditionDiagnostic
                {
                    Kind = ConditionDiagnosticKind.EvaluationError,
                    Message = "Completion evaluation failed: " +
                        exception.GetType().Name + ": " + exception.Message
                });
                return false;
            }
        }

        private static bool AnyMarkerMatches(string[]? markers,
            IGameState state, List<ConditionDiagnostic> diagnostics)
        {
            if (markers == null) return false;

            bool matched = false;
            for (int index = 0; index < markers.Length; index++)
            {
                string? field = markers[index];
                if (string.IsNullOrEmpty(field))
                {
                    diagnostics.Add(new ConditionDiagnostic
                    {
                        ConditionIndex = index,
                        Kind = ConditionDiagnosticKind.InvalidCondition,
                        Message = "Marker list contains an empty field name."
                    });
                    continue;
                }

                try
                {
                    if (state.GetBool(field!)) matched = true;
                }
                catch (Exception exception)
                {
                    diagnostics.Add(new ConditionDiagnostic
                    {
                        ConditionIndex = index,
                        Field = field,
                        Kind = ConditionDiagnosticKind.UnknownField,
                        Message = "Failed to read marker field '" + field + "': " +
                            exception.GetType().Name + ": " + exception.Message
                    });
                }
            }
            return matched;
        }

        private static int ComputeCurrentStage(IReadOnlyList<GoalEvaluation> goals)
        {
            int currentStage = -1;
            for (int index = 0; index < goals.Count; index++)
            {
                GoalEvaluation goal = goals[index];
                if (!string.Equals(goal.Kind, "required", StringComparison.Ordinal))
                    continue;
                if (!goal.HasStage) continue;
                if (goal.State == GoalState.Completed ||
                    goal.State == GoalState.Superseded)
                    continue;
                if (currentStage < 0 || goal.Stage < currentStage)
                    currentStage = goal.Stage;
            }
            return currentStage;
        }

        private static int Compare(IndexedGoal left, IndexedGoal right,
            int currentStage)
        {
            int stateOrder = ((int)left.Goal.State).CompareTo((int)right.Goal.State);
            if (stateOrder != 0) return stateOrder;

            if (left.Goal.HasStage != right.Goal.HasStage)
                return left.Goal.HasStage ? -1 : 1;

            if (left.Goal.HasStage && right.Goal.HasStage)
            {
                long leftDistance = Math.Abs((long)left.Goal.Stage - currentStage);
                long rightDistance = Math.Abs((long)right.Goal.Stage - currentStage);
                int distanceOrder = leftDistance.CompareTo(rightDistance);
                if (distanceOrder != 0) return distanceOrder;

                int stageOrder = left.Goal.Stage.CompareTo(right.Goal.Stage);
                if (stageOrder != 0) return stageOrder;
            }

            return left.OriginalIndex.CompareTo(right.OriginalIndex);
        }

        private static List<GoalGroup> BuildGroups(
            IReadOnlyList<GoalEvaluation> ordered)
        {
            List<GoalGroup> groups = new List<GoalGroup>();
            Dictionary<string, List<GoalEvaluation>> byId =
                new Dictionary<string, List<GoalEvaluation>>(StringComparer.Ordinal);
            List<string> order = new List<string>();

            for (int index = 0; index < ordered.Count; index++)
            {
                GoalEvaluation goal = ordered[index];
                string? groupId = goal.Group;
                if (string.IsNullOrEmpty(groupId)) continue;

                if (!byId.TryGetValue(groupId!, out List<GoalEvaluation>? members))
                {
                    members = new List<GoalEvaluation>();
                    byId[groupId!] = members;
                    order.Add(groupId!);
                }
                members.Add(goal);
            }

            for (int index = 0; index < order.Count; index++)
            {
                string groupId = order[index];
                groups.Add(new GoalGroup
                {
                    Id = groupId,
                    Goals = byId[groupId]
                });
            }
            return groups;
        }

        private readonly struct IndexedGoal
        {
            public IndexedGoal(GoalEvaluation goal, int originalIndex)
            {
                Goal = goal;
                OriginalIndex = originalIndex;
            }

            public GoalEvaluation Goal { get; }
            public int OriginalIndex { get; }
        }
    }
}
