using System;

namespace HallownestWayfinder
{
    public enum SceneResolutionDecision
    {
        PreciseNavigation,
        RegionHintOnly,
        DenyPrecise
    }

    public sealed class SceneResolutionResult
    {
        public SceneResolutionDecision Decision { get; set; }
        public string? Scene { get; set; }
        public string? Rule { get; set; }
        public string? Reason { get; set; }
    }

    /// <summary>
    /// Reads the frozen v3.4.4 _sceneResolutionContract and decides whether a step
    /// may produce a precise navigation target. Legacy TargetScene / AppScene are
    /// never read here, so they can never become a destination, override the
    /// contract, bypass the status check or act as a fallback (R7 / R8).
    /// </summary>
    public static class SceneResolver
    {
        private const string DefaultPlaceholderPrefix = "Unverified_";
        private const string RequirementExists = "EXISTS";
        private const string RequirementNotEmpty = "NOT_EMPTY";
        private const string RequirementNotPlaceholder = "NOT_PLACEHOLDER";

        public static SceneResolutionResult Resolve(RouteStep? step,
            SceneResolutionContract? contract)
        {
            if (step == null) return DenyPrecise("R1", "Step is missing.");
            if (contract == null) return DenyPrecise("R1", "Scene resolution contract is missing.");

            string? status = step.TargetSceneStatus;
            if (string.IsNullOrEmpty(status))
                return DenyPrecise("R1", "TargetSceneStatus is missing.");

            SceneResolutionState? state;
            if (contract.States == null ||
                !contract.States.TryGetValue(status!, out state) || state == null)
                return DenyPrecise("R1", "TargetSceneStatus '" + status +
                    "' is not defined by the contract.");

            if (state.AllowPreciseNavigation)
            {
                if (IsValidGoalScene(step.GoalScene, contract, state))
                {
                    return new SceneResolutionResult
                    {
                        Decision = SceneResolutionDecision.PreciseNavigation,
                        Scene = step.GoalScene,
                        Rule = "R3"
                    };
                }
                return DenyPrecise("R4", "GoalScene is missing, empty, a placeholder or unknown.");
            }

            if (state.AllowRegionHint && IsUsableRegionScene(step.NavigationStartScene, contract))
            {
                return new SceneResolutionResult
                {
                    Decision = SceneResolutionDecision.RegionHintOnly,
                    Scene = step.NavigationStartScene,
                    Rule = "R5"
                };
            }

            return DenyPrecise("R6",
                "TargetSceneStatus '" + status + "' forbids precise navigation and no usable region hint exists.");
        }

        private static bool IsValidGoalScene(string? goal, SceneResolutionContract contract,
            SceneResolutionState state)
        {
            string[]? required = state.GoalValidityRequired;
            if (required == null || required.Length == 0) return false;

            foreach (string requirement in required)
            {
                if (requirement == RequirementNotEmpty)
                {
                    if (string.IsNullOrEmpty(goal)) return false;
                    continue;
                }
                if (requirement == RequirementNotPlaceholder)
                {
                    if (string.IsNullOrEmpty(goal) || IsPlaceholder(goal!, contract)) return false;
                    continue;
                }
                if (requirement == RequirementExists)
                {
                    if (string.IsNullOrEmpty(goal) || !VanillaRouteGraph.ContainsScene(goal)) return false;
                    continue;
                }

                // Unknown validity requirements fail closed instead of being skipped.
                return false;
            }

            return !string.IsNullOrEmpty(goal) && !IsPlaceholder(goal!, contract);
        }

        private static bool IsUsableRegionScene(string? scene, SceneResolutionContract contract) =>
            !string.IsNullOrEmpty(scene) && !IsPlaceholder(scene!, contract);

        public static bool IsPlaceholder(string scene, SceneResolutionContract? contract)
        {
            string prefix = contract?.PlaceholderPrefix ?? DefaultPlaceholderPrefix;
            if (prefix.Length == 0) prefix = DefaultPlaceholderPrefix;
            return scene.StartsWith(prefix, StringComparison.Ordinal);
        }

        private static SceneResolutionResult DenyPrecise(string rule, string reason) =>
            new SceneResolutionResult
            {
                Decision = SceneResolutionDecision.DenyPrecise,
                Rule = rule,
                Reason = reason
            };
    }
}
