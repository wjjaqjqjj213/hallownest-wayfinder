using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace HallownestWayfinder
{
    /// <summary>
    /// Reads the two serialized shapes accepted for Reachability and ActivationRequirements:
    /// a flat array of conditions is one AND branch, and a nested array is OR-of-AND.
    /// An empty array stays zero branches. Null or a missing field yields zero branches.
    /// Malformed shapes fail explicitly instead of silently changing their meaning.
    /// </summary>
    public sealed class OrAndConverter : JsonConverter<PlayerDataPrerequisite[][]>
    {
        public override PlayerDataPrerequisite[][] ReadJson(JsonReader reader, Type objectType,
            PlayerDataPrerequisite[][]? existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
                return Array.Empty<PlayerDataPrerequisite[]>();

            JToken token = JToken.Load(reader);
            if (token.Type != JTokenType.Array)
            {
                throw new JsonSerializationException(
                    "Expected a JSON array for OR-of-AND prerequisites, but found " + token.Type + ".");
            }

            JArray array = (JArray)token;
            if (array.Count == 0)
                return Array.Empty<PlayerDataPrerequisite[]>();

            if (array[0].Type == JTokenType.Array)
            {
                for (int i = 0; i < array.Count; i++)
                {
                    if (array[i].Type != JTokenType.Array)
                    {
                        throw new JsonSerializationException(
                            "Malformed OR-of-AND prerequisites: cannot mix nested branches and flat conditions (index " + i + ").");
                    }

                    JArray branch = (JArray)array[i];
                    for (int j = 0; j < branch.Count; j++)
                    {
                        if (branch[j].Type != JTokenType.Object)
                        {
                            throw new JsonSerializationException(
                                "Malformed OR-of-AND prerequisites: each branch condition must be an object (branch " + i + ", index " + j + ").");
                        }
                    }
                }

                PlayerDataPrerequisite[][]? nested = array.ToObject<PlayerDataPrerequisite[][]>(serializer);
                return nested ?? Array.Empty<PlayerDataPrerequisite[]>();
            }

            for (int i = 0; i < array.Count; i++)
            {
                if (array[i].Type != JTokenType.Object)
                {
                    throw new JsonSerializationException(
                        "Malformed OR-of-AND prerequisites: flat conditions must be objects; use nested arrays for OR branches (index " + i + ").");
                }
            }

            PlayerDataPrerequisite[] singleBranch = array.ToObject<PlayerDataPrerequisite[]>(serializer)
                ?? Array.Empty<PlayerDataPrerequisite>();
            return new[] { singleBranch };
        }

        public override void WriteJson(JsonWriter writer, PlayerDataPrerequisite[][]? value, JsonSerializer serializer)
        {
            if (value == null)
            {
                writer.WriteNull();
                return;
            }

            writer.WriteStartArray();
            foreach (PlayerDataPrerequisite[] branch in value)
            {
                writer.WriteStartArray();
                if (branch != null)
                {
                    foreach (PlayerDataPrerequisite condition in branch)
                        serializer.Serialize(writer, condition);
                }
                writer.WriteEndArray();
            }
            writer.WriteEndArray();
        }
    }
}
