using System;
using System.Collections.Generic;
using System.Globalization;

namespace HallownestWayfinder
{
    /// <summary>
    /// Formats the HUD detail lines for a story guide view: side-by-side
    /// Available goals, the reason line for a non-Available focus, and folded
    /// Blocked / ReachableMismatch / Deprioritized buckets. Completed and
    /// Superseded goals are never listed as objectives.
    /// </summary>
    public static class StoryGuidePresentation
    {
        public const int MaxListedGoals = 4;

        public static string BuildDetailText(StoryGuideView? view, GoalEvaluation? focus)
        {
            if (view == null) return string.Empty;
            List<string> lines = new List<string>();

            if (focus != null && focus.State == GoalState.Available)
            {
                List<string> others = new List<string>();
                foreach (GoalEvaluation goal in view.Available)
                {
                    if (string.Equals(goal.StepId, focus.StepId, StringComparison.Ordinal))
                        continue;
                    others.Add(TitleOf(view, goal));
                }
                if (others.Count > 0)
                {
                    lines.Add(string.Format(CultureInfo.InvariantCulture,
                        LocalizationService.Text("story_also_available"), JoinTitles(others)));
                }
            }

            if (focus != null && focus.State != GoalState.Available)
            {
                string reason = FocusReason(view, focus);
                if (reason.Length > 0) lines.Add(reason);
            }

            AppendBucket(lines, view, view.Blocked, "story_blocked", focus);
            AppendBucket(lines, view, view.ReachabilityMismatch,
                "story_reachability_mismatch", focus);
            AppendBucket(lines, view, view.Deprioritized, "story_deprioritized", focus);
            return string.Join("\n", lines);
        }

        private static string FocusReason(StoryGuideView view, GoalEvaluation focus)
        {
            RouteStep? step = view.StepOf(focus);
            if (step == null) return string.Empty;

            if (focus.State == GoalState.Blocked)
            {
                return !string.IsNullOrEmpty(step.BlockHint)
                    ? step.BlockHint!
                    : LocalizationService.Text("story_blocked_default");
            }

            if (focus.State == GoalState.ReachableMismatch)
            {
                List<string> hints = new List<string>();
                AddDynamicHints(hints, step, focus.Reachability);
                AddDynamicHints(hints, step, focus.ActivationRequirements);
                if (hints.Count > 0) return string.Join("；", hints);
                return !string.IsNullOrEmpty(step.BlockHint)
                    ? step.BlockHint!
                    : LocalizationService.Text("story_reachability_default");
            }

            return string.Empty;
        }

        private static void AddDynamicHints(List<string> hints, RouteStep step,
            ConditionEvaluationResult result)
        {
            if (result.IsSatisfied || step.DynamicHintMap == null) return;

            for (int index = 0; index < result.UnsatisfiedFields.Count; index++)
            {
                string field = result.UnsatisfiedFields[index];
                if (!step.DynamicHintMap.TryGetValue(field, out string? hint) ||
                    string.IsNullOrEmpty(hint) || hints.Contains(hint!))
                    continue;
                hints.Add(hint!);
            }
        }

        private static void AppendBucket(List<string> lines, StoryGuideView view,
            IReadOnlyList<GoalEvaluation> goals, string textKey, GoalEvaluation? focus)
        {
            if (goals.Count == 0) return;

            List<string> titles = new List<string>();
            for (int index = 0; index < goals.Count; index++)
            {
                GoalEvaluation goal = goals[index];
                if (focus != null &&
                    string.Equals(goal.StepId, focus.StepId, StringComparison.Ordinal))
                    continue;
                titles.Add(TitleOf(view, goal));
            }
            if (titles.Count == 0) return;

            lines.Add(string.Format(CultureInfo.InvariantCulture,
                LocalizationService.Text(textKey), JoinTitles(titles)));
        }

        private static string TitleOf(StoryGuideView view, GoalEvaluation goal)
        {
            RouteStep? step = view.StepOf(goal);
            return step == null ? goal.StepId : LocalizationService.StepTitle(step);
        }

        private static string JoinTitles(List<string> titles)
        {
            if (titles.Count <= MaxListedGoals)
                return string.Join("、", titles);

            string head = string.Join("、", titles.GetRange(0, MaxListedGoals));
            return string.Format(CultureInfo.InvariantCulture,
                LocalizationService.Text("story_more"), head, titles.Count);
        }
    }
}
