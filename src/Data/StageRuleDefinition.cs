using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace HallownestWayfinder
{
    public sealed class StageRuleDefinition
    {
        public string? Definition { get; set; }
        public string? Independent { get; set; }
        public string? DisplayOnly { get; set; }
        public string? NoImplicitDependency { get; set; }

        [JsonExtensionData]
        public Dictionary<string, JToken>? ExtensionData { get; set; }
    }
}
