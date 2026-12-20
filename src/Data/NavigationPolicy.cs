using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace HallownestWayfinder
{
    public sealed class NavigationPolicy
    {
        public string? DeclaredDecision { get; set; }
        public string? Reason { get; set; }

        [JsonExtensionData]
        public Dictionary<string, JToken>? ExtensionData { get; set; }
    }
}
