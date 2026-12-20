using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace HallownestWayfinder
{
    public sealed class SceneResolutionContract
    {
        public string? Version { get; set; }
        public string[]? FieldPriority { get; set; }
        public string? PlaceholderPrefix { get; set; }
        public Dictionary<string, SceneResolutionState>? States { get; set; }
        public string[]? Rules { get; set; }
        public SceneLegacyFieldPolicy? LegacyTargetScene { get; set; }
        public string[]? LegacyFields { get; set; }
        public SceneLegacyFieldPolicy? LegacyAppScene { get; set; }

        [JsonExtensionData]
        public Dictionary<string, JToken>? ExtensionData { get; set; }
    }

    public sealed class SceneResolutionState
    {
        public bool AllowPreciseNavigation { get; set; }
        public bool AllowRegionHint { get; set; }
        public string[]? GoalValidityRequired { get; set; }

        [JsonExtensionData]
        public Dictionary<string, JToken>? ExtensionData { get; set; }
    }

    public sealed class SceneLegacyFieldPolicy
    {
        public string? Role { get; set; }
        public bool CanOverrideContract { get; set; }
        public bool CanBypassStatusCheck { get; set; }
        public bool CanBeFallbackDestination { get; set; }

        [JsonExtensionData]
        public Dictionary<string, JToken>? ExtensionData { get; set; }
    }
}
