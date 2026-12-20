using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace HallownestWayfinder
{
    public sealed class RoutePlan
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string EnglishName { get; set; } = string.Empty;
        public IReadOnlyList<RouteStep> Steps { get; set; } = Array.Empty<RouteStep>();
        public bool IsSaveCompletion { get; set; }

        [JsonProperty("_design")]
        public string? Design { get; set; }

        [JsonProperty("_stateModel")]
        public string? StateModel { get; set; }

        [JsonProperty("_scheduling")]
        public string? Scheduling { get; set; }

        [JsonProperty("_stageRule")]
        public StageRuleDefinition? StageRule { get; set; }

        [JsonProperty("_stageRule_optional")]
        public string? StageRuleOptional { get; set; }

        [JsonProperty("_sceneResolutionContract")]
        public SceneResolutionContract? SceneResolutionContract { get; set; }
    }
}
