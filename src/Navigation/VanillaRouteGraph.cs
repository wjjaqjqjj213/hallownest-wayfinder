using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace HallownestWayfinder
{
    /// <summary>
    /// Independent vanilla graph. It stores only room connectivity facts;
    /// the pathfinding algorithm belongs to Hallownest Wayfinder.
    /// </summary>
    public static class VanillaRouteGraph
    {
        private sealed class Edge
        {
            public string Door = string.Empty;
            public string TargetScene = string.Empty;
            public string? RequiredPlayerBool;
        }

        private static readonly char[] FieldSeparator = { '|' };
        private static readonly Dictionary<string, List<Edge>> Edges = Load();
        private static readonly string[] RequiredFields = CollectRequiredFields();
        private static readonly Dictionary<string, string> Cache = new Dictionary<string, string>();
        private static IGameState? _gameState;
        private static string? _accessSignature;

        public static void SetGameState(IGameState state)
        {
            string signature = AccessSignature(state);
            if (!string.Equals(signature, _accessSignature, StringComparison.Ordinal))
            {
                Cache.Clear();
                _accessSignature = signature;
            }
            _gameState = state;
        }

        public static bool TryGetNextDoor(string? fromScene, string? targetScene, out string? door)
        {
            door = null;
            if (fromScene == null || fromScene.Length == 0 ||
                targetScene == null || targetScene.Length == 0 ||
                fromScene == targetScene)
                return false;

            string cacheKey = fromScene + "\n" + targetScene;
            if (Cache.TryGetValue(cacheKey, out string cachedDoor))
            {
                door = cachedDoor;
                return !string.IsNullOrEmpty(door);
            }

            // FIFO frontier stored in a list with a head cursor (no Queue<T>, which
            // lives in mscorlib on Mono but in System.dll on .NET Framework).
            List<string> frontier = new List<string> { fromScene };
            int head = 0;
            HashSet<string> visited = new HashSet<string>(StringComparer.Ordinal) { fromScene };
            Dictionary<string, Tuple<string, string>> previous = new Dictionary<string, Tuple<string, string>>();

            while (head < frontier.Count)
            {
                string scene = frontier[head++];
                if (!Edges.TryGetValue(scene, out List<Edge>? outgoing)) continue;

                foreach (Edge edge in outgoing)
                {
                    if (!IsAvailable(edge)) continue;
                    if (!visited.Add(edge.TargetScene)) continue;
                    previous[edge.TargetScene] = Tuple.Create(scene, edge.Door);
                    if (edge.TargetScene == targetScene)
                    {
                        string cursor = targetScene;
                        string firstDoor = edge.Door;
                        while (previous.TryGetValue(cursor, out Tuple<string, string>? step))
                        {
                            firstDoor = step.Item2;
                            cursor = step.Item1;
                            if (cursor == fromScene) break;
                        }
                        Cache[cacheKey] = firstDoor;
                        door = firstDoor;
                        return true;
                    }
                    frontier.Add(edge.TargetScene);
                }
            }

            Cache[cacheKey] = string.Empty;
            return false;
        }

        public static IReadOnlyList<string> GetDoorNames(string? scene)
        {
            if (string.IsNullOrEmpty(scene) ||
                !Edges.TryGetValue(scene!, out List<Edge>? outgoing))
                return Array.Empty<string>();

            List<string> doors = new List<string>();
            foreach (Edge edge in outgoing)
                if (!doors.Contains(edge.Door)) doors.Add(edge.Door);
            return doors;
        }

        public static bool ContainsScene(string? scene)
        {
            if (string.IsNullOrEmpty(scene)) return false;
            if (Edges.ContainsKey(scene!)) return true;
            foreach (List<Edge> edges in Edges.Values)
                foreach (Edge edge in edges)
                    if (edge.TargetScene == scene) return true;
            return false;
        }

        private static Dictionary<string, List<Edge>> Load()
        {
            Dictionary<string, List<Edge>> result = new Dictionary<string, List<Edge>>(StringComparer.Ordinal);
            Assembly assembly = Assembly.GetExecutingAssembly();
            string? resource = null;
            foreach (string name in assembly.GetManifestResourceNames())
                if (name.EndsWith("vanilla_transitions.txt", StringComparison.OrdinalIgnoreCase)) resource = name;

            if (resource == null) return result;
            using (Stream? stream = assembly.GetManifestResourceStream(resource))
            {
                if (stream == null) return result;
                using (StreamReader reader = new StreamReader(stream))
                {
                    string? line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (line.Length == 0 || line[0] == '#') continue;
                        string[] parts = line.Split(FieldSeparator);
                        if (parts.Length != 5) continue;
                        if (!result.TryGetValue(parts[0], out List<Edge>? list))
                            result[parts[0]] = list = new List<Edge>();
                        list.Add(new Edge
                        {
                            Door = parts[1],
                            TargetScene = parts[2],
                            RequiredPlayerBool = parts[4].Length > 0
                                ? parts[4]
                                : null
                        });
                    }
                }
            }
            return result;
        }

        public static IReadOnlyList<string> ValidateRequirements()
        {
            List<string> errors = new List<string>();
            foreach (string field in RequiredFields)
            {
                FieldInfo? playerField = typeof(PlayerData).GetField(field,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (playerField?.FieldType != typeof(bool))
                    errors.Add("PlayerData." + field + " is not a valid Boolean field.");
            }
            return errors;
        }

        private static bool IsAvailable(Edge edge)
        {
            string? field = edge.RequiredPlayerBool;
            return field == null || (_gameState != null && _gameState.GetBool(field));
        }

        private static string AccessSignature(IGameState state)
        {
            char[] signature = new char[RequiredFields.Length];
            for (int index = 0; index < RequiredFields.Length; index++)
                signature[index] = state.GetBool(RequiredFields[index]) ? '1' : '0';
            return new string(signature);
        }

        private static string[] CollectRequiredFields()
        {
            HashSet<string> fields = new HashSet<string>(StringComparer.Ordinal);
            foreach (List<Edge> edges in Edges.Values)
                foreach (Edge edge in edges)
                    if (edge.RequiredPlayerBool != null) fields.Add(edge.RequiredPlayerBool);

            string[] result = new string[fields.Count];
            fields.CopyTo(result);
            Array.Sort(result, StringComparer.Ordinal);
            return result;
        }
    }
}

