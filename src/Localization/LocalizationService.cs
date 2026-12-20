using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace HallownestWayfinder
{
    public static class LocalizationService
    {
        private sealed class StepTranslation
        {
            public string Title { get; set; } = string.Empty;
            public string Hint { get; set; } = string.Empty;
        }

        private static readonly Dictionary<string, StepTranslation> PortugueseSteps =
            new Dictionary<string, StepTranslation>();

        private static readonly Dictionary<string, StepTranslation> EnglishSteps =
            new Dictionary<string, StepTranslation>();

        private static readonly Dictionary<string, string> PortugueseUi =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> EnglishUi =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly char[] ColumnSeparator = { '|' };

        private static int _language;
        private static bool _loaded;
        private static bool _isEnglish;

        public static void SetLanguage(int language)
        {
            _language = Math.Max(0, Math.Min(language, 2));
            EnsureLoaded();
            _isEnglish = DetectEnglish();
        }

        public static bool IsEnglish => _isEnglish;

        // Test seams: production code always uses the defaults below.
        internal static Func<bool?> GameLanguageIsPortuguese =
            ReadGameLanguageIsPortuguese;
        internal static Func<bool> SystemLanguageIsPortuguese =
            ReadSystemLanguageIsPortuguese;

        private static bool? ReadGameLanguageIsPortuguese()
        {
            try
            {
                // Hollow Knight 1.5.12620 (Modding API v78) moved the Language
                // class out of Assembly-CSharp into TeamCherry.Localization.
                return TeamCherry.Localization.Language.CurrentLanguage() ==
                    TeamCherry.Localization.LanguageCode.PT;
            }
            catch
            {
                return null;
            }
        }

        private static bool ReadSystemLanguageIsPortuguese() =>
            Application.systemLanguage == SystemLanguage.Portuguese;

        private static bool DetectEnglish()
        {
            if (_language == 1) return false;
            if (_language == 2) return true;

            bool? gameLanguageIsPortuguese = GameLanguageIsPortuguese();
            if (gameLanguageIsPortuguese.HasValue)
                return !gameLanguageIsPortuguese.Value;

            try
            {
                // Fall back to the operating-system language below.
                return !SystemLanguageIsPortuguese();
            }
            catch
            {
                // Never fail closed on a localized HUD.
                return true;
            }
        }

        public static string Text(string key)
        {
            EnsureLoaded();
            Dictionary<string, string> preferred = IsEnglish ? EnglishUi : PortugueseUi;
            Dictionary<string, string> fallback = IsEnglish ? PortugueseUi : EnglishUi;
            if (preferred.TryGetValue(key, out string value)) return value;
            return fallback.TryGetValue(key, out value) ? value : key;
        }

        public static string RouteName(RoutePlan route)
        {
            string localized = Text("route." + route.Id);
            if (localized != "route." + route.Id) return localized;
            return IsEnglish && !string.IsNullOrEmpty(route.EnglishName) ? route.EnglishName : route.Name;
        }

        public static string StepTitle(RouteStep step)
        {
            EnsureLoaded();
            Dictionary<string, StepTranslation> preferred =
                IsEnglish ? EnglishSteps : PortugueseSteps;
            Dictionary<string, StepTranslation> fallback =
                IsEnglish ? PortugueseSteps : EnglishSteps;
            if (preferred.TryGetValue(step.Id, out StepTranslation value) &&
                !string.IsNullOrEmpty(value.Title)) return value.Title;
            if (fallback.TryGetValue(step.Id, out value) &&
                !string.IsNullOrEmpty(value.Title)) return value.Title;
            // Story guide steps are not in the en/pt tables; their no-spoiler
            // Chinese title is the designed fallback text.
            if (!string.IsNullOrEmpty(step.NoSpoilerTitle)) return step.NoSpoilerTitle!;
            return step.Id;
        }

        public static string StepHint(RouteStep step)
        {
            EnsureLoaded();
            Dictionary<string, StepTranslation> preferred =
                IsEnglish ? EnglishSteps : PortugueseSteps;
            Dictionary<string, StepTranslation> fallback =
                IsEnglish ? PortugueseSteps : EnglishSteps;
            if (preferred.TryGetValue(step.Id, out StepTranslation value) &&
                !string.IsNullOrEmpty(value.Hint)) return value.Hint;
            if (fallback.TryGetValue(step.Id, out value) &&
                !string.IsNullOrEmpty(value.Hint)) return value.Hint;
            if (!string.IsNullOrEmpty(step.NoSpoilerHint)) return step.NoSpoilerHint!;
            return step.Id;
        }

        public static string? StepTransport(RouteStep step)
        {
            string? instruction = step.TransportInstruction;
            if (instruction == null || instruction.Length == 0) return null;
            return step.Id == "c03_dirtmouth"
                ? Text("last_stag_to_dirtmouth")
                : instruction;
        }

        private static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            Load("HallownestWayfinder.Assets.localization_pt.txt", PortugueseSteps, PortugueseUi);
            Load("HallownestWayfinder.Assets.localization_en.txt", EnglishSteps, EnglishUi);
        }

        private static void Load(string resourceName,
            Dictionary<string, StepTranslation> steps, Dictionary<string, string> ui)
        {
            Assembly assembly = Assembly.GetExecutingAssembly();
            using (Stream? stream = assembly.GetManifestResourceStream(resourceName))
            {
                if (stream == null) return;
                using (StreamReader reader = new StreamReader(stream))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (string.IsNullOrWhiteSpace(line) || line[0] == '#') continue;
                        string[] columns = line.Split(ColumnSeparator, 3);
                        if (columns.Length >= 2 && columns[0].Length > 0 && columns[0][0] == '@')
                        {
                            ui[columns[0].Substring(1)] = columns[1];
                            continue;
                        }
                        if (columns.Length != 3) continue;
                        steps[columns[0]] = new StepTranslation
                        {
                            Title = columns[1],
                            Hint = columns[2]
                        };
                    }
                }
            }
        }
    }
}
