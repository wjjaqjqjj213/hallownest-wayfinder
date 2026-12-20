using System;
using System.Collections.Generic;

namespace HallownestWayfinder
{
    /// <summary>
    /// Read-only HUD projection of one ScheduleResult. It keeps the six-state
    /// buckets intact so the presentation layer can show primary goals side by
    /// side, fold secondary states and hide Completed/Superseded goals without
    /// ever re-judging a goal's state or filtering it out of the schedule.
    /// </summary>
    public sealed class StoryGuideView
    {
        private readonly Dictionary<string, RouteStep> _stepsById =
            new Dictionary<string, RouteStep>(StringComparer.Ordinal);
        private readonly List<GoalEvaluation> _focusCandidates =
            new List<GoalEvaluation>();

        private StoryGuideView(RoutePlan route, ScheduleResult schedule,
            List<GoalEvaluation> available, List<GoalEvaluation> blocked,
            List<GoalEvaluation> reachabilityMismatch, List<GoalEvaluation> deprioritized,
            List<GoalEvaluation> superseded, List<GoalEvaluation> completed)
        {
            Route = route;
            Schedule = schedule;
            Available = available;
            Blocked = blocked;
            ReachabilityMismatch = reachabilityMismatch;
            Deprioritized = deprioritized;
            Superseded = superseded;
            Completed = completed;

            for (int index = 0; index < route.Steps.Count; index++)
            {
                RouteStep step = route.Steps[index];
                if (step != null && !_stepsById.ContainsKey(step.Id))
                    _stepsById[step.Id] = step;
            }

            if (IsComplete) return;

            if (available.Count > 0)
            {
                _focusCandidates.AddRange(available);
                return;
            }

            // No primary recommendation exists: keep the earliest secondary goal
            // visible so the HUD never goes blank while unfinished goals remain.
            for (int index = 0; index < schedule.Goals.Count; index++)
            {
                GoalEvaluation goal = schedule.Goals[index];
                if (goal.State == GoalState.Blocked ||
                    goal.State == GoalState.ReachableMismatch ||
                    goal.State == GoalState.Deprioritized)
                    _focusCandidates.Add(goal);
            }
        }

        public RoutePlan Route { get; }
        public ScheduleResult Schedule { get; }
        public IReadOnlyList<GoalEvaluation> Available { get; }
        public IReadOnlyList<GoalEvaluation> Blocked { get; }
        public IReadOnlyList<GoalEvaluation> ReachabilityMismatch { get; }
        public IReadOnlyList<GoalEvaluation> Deprioritized { get; }
        public IReadOnlyList<GoalEvaluation> Superseded { get; }
        public IReadOnlyList<GoalEvaluation> Completed { get; }
        public IReadOnlyList<GoalEvaluation> FocusCandidates => _focusCandidates;
        public int CompletedCount => Completed.Count;
        public int TotalCount => Schedule.Goals.Count;
        public int CurrentStage => Schedule.CurrentStage;

        /// <summary>
        /// A story route is complete when nothing is left to recommend or warn
        /// about: no Available, Blocked or ReachableMismatch goals remain.
        /// Remaining Deprioritized/Superseded goals are secondary only.
        /// </summary>
        public bool IsComplete =>
            Available.Count == 0 && Blocked.Count == 0 && ReachabilityMismatch.Count == 0;

        public GoalEvaluation? Focus(int offset)
        {
            if (_focusCandidates.Count == 0) return null;
            int normalized = offset % _focusCandidates.Count;
            if (normalized < 0) normalized += _focusCandidates.Count;
            return _focusCandidates[normalized];
        }

        public RouteStep? StepOf(GoalEvaluation? goal)
        {
            if (goal == null) return null;
            return _stepsById.TryGetValue(goal.StepId, out RouteStep? step) ? step : null;
        }

        public static StoryGuideView Create(RoutePlan route, ScheduleResult schedule)
        {
            if (route == null) throw new ArgumentNullException(nameof(route));
            if (schedule == null) throw new ArgumentNullException(nameof(schedule));

            List<GoalEvaluation> available = new List<GoalEvaluation>();
            List<GoalEvaluation> blocked = new List<GoalEvaluation>();
            List<GoalEvaluation> reachabilityMismatch = new List<GoalEvaluation>();
            List<GoalEvaluation> deprioritized = new List<GoalEvaluation>();
            List<GoalEvaluation> superseded = new List<GoalEvaluation>();
            List<GoalEvaluation> completed = new List<GoalEvaluation>();

            for (int index = 0; index < schedule.Goals.Count; index++)
            {
                GoalEvaluation goal = schedule.Goals[index];
                switch (goal.State)
                {
                    case GoalState.Completed:
                        completed.Add(goal);
                        break;
                    case GoalState.Superseded:
                        superseded.Add(goal);
                        break;
                    case GoalState.Blocked:
                        blocked.Add(goal);
                        break;
                    case GoalState.ReachableMismatch:
                        reachabilityMismatch.Add(goal);
                        break;
                    case GoalState.Deprioritized:
                        deprioritized.Add(goal);
                        break;
                    default:
                        available.Add(goal);
                        break;
                }
            }

            return new StoryGuideView(route, schedule, available, blocked,
                reachabilityMismatch, deprioritized, superseded, completed);
        }
    }
}
