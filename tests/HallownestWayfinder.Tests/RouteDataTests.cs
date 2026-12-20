using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace HallownestWayfinder.Tests
{
    public sealed class RouteDataTests
    {
        private static readonly string AssetsDirectory =
            Path.Combine(AppContext.BaseDirectory, "Assets");
        private static readonly char[] LocalizationSeparator = { '|' };

        [Fact]
        public void EveryReferencedIconExists()
        {
            foreach ((RoutePlan route, RouteStep step) in AllSteps())
            {
                if (string.IsNullOrEmpty(step.Icon)) continue;

                string path = Path.Combine(AssetsDirectory, step.Icon);
                Assert.True(File.Exists(path),
                    $"Route '{route.Id}', step '{step.Id}' references missing icon '{step.Icon}'.");
            }
        }

        [Fact]
        public void EmbeddedRouteDataLoadsEveryCanonicalRouteAndStep()
        {
            Dictionary<string, int> expected = new Dictionary<string, int>
            {
                ["completion_112"] = 155,
                ["speedrun_5h"] = 49,
                ["grubs_46"] = 44,
                ["save_completion"] = 154,
                ["story_guide"] = 14,
                ["story_guide_optional"] = 7
            };

            Assert.Equal(expected.Count, RouteCatalog.Routes.Count);
            foreach (RoutePlan route in RouteCatalog.Routes)
            {
                Assert.True(expected.TryGetValue(route.Id, out int stepCount),
                    $"Unexpected route '{route.Id}'.");
                Assert.Equal(stepCount, route.Steps.Count);
            }
        }

        [Fact]
        public void EveryGrubSceneBelongsToTheCanonicalFortySixGrubs()
        {
            RouteStep[] grubSteps = Route("grubs_46").Steps.ToArray();
            HashSet<string> scenes = new HashSet<string>(
                grubSteps.Select(step => step.Completion.GrubScene!),
                StringComparer.Ordinal);

            Assert.Equal(46, grubSteps.Sum(step => step.Completion.GrubCountInScene));
            foreach ((RoutePlan route, RouteStep step) in AllSteps())
            {
                string? scene = step.Completion.GrubScene;
                if (scene == null || scene.Length == 0) continue;

                Assert.Contains(scene, scenes);
            }
        }

        [Fact]
        public void StepIdsAreUniqueInsideEachRoute()
        {
            foreach (RoutePlan route in RouteCatalog.Routes)
            {
                string[] duplicates = route.Steps
                    .GroupBy(step => step.Id, StringComparer.Ordinal)
                    .Where(group => group.Count() > 1)
                    .Select(group => group.Key)
                    .ToArray();

                Assert.True(duplicates.Length == 0,
                    $"Route '{route.Id}' has duplicate IDs: {string.Join(", ", duplicates)}");
            }
        }

        [Fact]
        public void EveryStepHasLocalizationOrNoSpoilerFallback()
        {
            HashSet<string> english = ReadLocalizationIds("localization_en.txt");
            HashSet<string> portuguese = ReadLocalizationIds("localization_pt.txt");

            foreach ((RoutePlan route, RouteStep step) in AllSteps())
            {
                bool localized = english.Contains(step.Id) && portuguese.Contains(step.Id);
                bool noSpoilerFallback =
                    !string.IsNullOrEmpty(step.NoSpoilerTitle) &&
                    !string.IsNullOrEmpty(step.NoSpoilerHint);
                Assert.True(localized || noSpoilerFallback,
                    $"Route '{route.Id}', step '{step.Id}' is missing localization and no-spoiler fallback.");
            }
        }

        [Fact]
        public void StoryGuideTitlesAndHintsFallBackToNoSpoilerChineseText()
        {
            RouteStep step = Route("story_guide").Steps.Single(candidate => candidate.Id == "sg01_crossroads");

            Assert.Equal(step.NoSpoilerTitle, LocalizationService.StepTitle(step));
            Assert.Equal(step.NoSpoilerHint, LocalizationService.StepHint(step));
            Assert.False(string.IsNullOrEmpty(LocalizationService.RouteName(Route("story_guide"))));
        }

        [Fact]
        public void InterfaceLocalizationKeysMatchBetweenLanguages()
        {
            HashSet<string> english = ReadUiLocalizationKeys("localization_en.txt");
            HashSet<string> portuguese = ReadUiLocalizationKeys("localization_pt.txt");

            Assert.NotEmpty(english);
            Assert.True(english.SetEquals(portuguese),
                "Portuguese and English interface localization keys differ.");
        }

        [Fact]
        public void EveryPlayerDataReferenceExistsWithTheExpectedType()
        {
            IReadOnlyList<string> errors = RouteDataValidator.Validate(RouteCatalog.Routes);
            Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors));
        }

        [Fact]
        public void SaveCompletionPrerequisitesAreStoredOnSteps()
        {
            HashSet<string> routeIds = new HashSet<string>(
                RouteCatalog.Routes.SelectMany(route => route.Steps).Select(step => step.Id),
                StringComparer.Ordinal);

            foreach (RouteStep step in Route("save_completion").Steps)
            {
                Assert.Contains(step.Id, routeIds);
                if (step.Prerequisites == null) continue;
                Assert.All(step.Prerequisites, alternative => Assert.NotEmpty(alternative));
            }
        }

        [Fact]
        public void NavigationRequirementsReferenceBooleanPlayerDataFields()
        {
            IReadOnlyList<string> errors = VanillaRouteGraph.ValidateRequirements();
            Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors));

            string[] transitions = File.ReadAllLines(
                Path.Combine(AssetsDirectory, "vanilla_transitions.txt"));
            string[][] rows = transitions
                .Where(line => line.Length > 0 && !line.StartsWith("#", StringComparison.Ordinal))
                .Select(line => line.Split('|'))
                .ToArray();
            Assert.All(rows, columns => Assert.Equal(5, columns.Length));

            string[][] gated = rows
                .Where(columns => columns[4].Length > 0)
                .ToArray();
            Assert.NotEmpty(gated);
        }

        [Fact]
        public void InitialRouteContainsAuthoredObjectWaypoints()
        {
            NavigationWaypoint[] points = Route("completion_112").Steps
                .Take(4)
                .Where(step => step.Navigation != null)
                .SelectMany(step => step.Navigation!)
                .ToArray();

            Assert.True(points.Length >= 4);
            Assert.All(points, point => Assert.False(string.IsNullOrEmpty(point.TargetObjectName)));
        }

        [Fact]
        public void DefaultKeyBindingsDoNotConflict()
        {
            RouteGlobalSettings settings = new RouteGlobalSettings();
            object?[] bindings =
            {
                typeof(RouteGlobalSettings).GetProperty("ToggleHudKey")?.GetValue(settings),
                typeof(RouteGlobalSettings).GetProperty("PreviousStepKey")?.GetValue(settings),
                typeof(RouteGlobalSettings).GetProperty("NextStepKey")?.GetValue(settings),
                typeof(RouteGlobalSettings).GetProperty("RecordWaypointKey")?.GetValue(settings),
                typeof(RouteGlobalSettings).GetProperty("ToggleFreeNavigationKey")?.GetValue(settings)
            };
            Assert.DoesNotContain(null, bindings);
            Assert.Equal(bindings.Length, bindings.Distinct().Count());
        }

        [Fact]
        public void WaypointRecorderSerializesCoordinatesForOpenRoomPoints()
        {
            NavigationWaypoint point = WaypointRecorder.CreateWaypoint(
                "Town", 12.345f, -4.566f, 0, null, 2.5f);

            string json = WaypointRecorder.SerializeSnippet(new[] { point });

            Assert.Contains("\"Navigation\"", json);
            Assert.Contains("\"X\": 12.35", json);
            Assert.Contains("\"Y\": -4.57", json);
            Assert.DoesNotContain("TargetObjectName", json);
        }

        [Fact]
        public void WaypointRecorderPrefersStableObjectNameForDoorPoints()
        {
            NavigationWaypoint point = WaypointRecorder.CreateWaypoint(
                "Town", 12f, -4f, 1, "bot1", 2.5f);

            string json = WaypointRecorder.SerializeSnippet(new[] { point });

            Assert.Contains("\"TargetObjectName\": \"bot1\"", json);
            Assert.DoesNotContain("\"X\"", json);
            Assert.DoesNotContain("\"Y\"", json);
        }

        [Fact]
        public void WaypointRecorderSelectsOnlyDoorsInsideCaptureRadius()
        {
            WaypointDoorCandidate[] doors =
            {
                new WaypointDoorCandidate { Name = "left1", X = 0f, Y = 0f },
                new WaypointDoorCandidate { Name = "right1", X = 5f, Y = 0f }
            };

            Assert.Equal("right1", WaypointRecorder.SelectNearestDoor(doors, 4f, 0f, 3f));
            Assert.Null(WaypointRecorder.SelectNearestDoor(doors, 4f, 0f, 0.5f));
        }

        [Fact]
        public void FreeNavigationDestinationsAreUniqueMappedScenes()
        {
            IReadOnlyList<FreeNavigationDestination> destinations =
                FreeNavigationCatalog.Destinations;

            Assert.Equal(destinations.Count + 1,
                FreeNavigationCatalog.MenuNames().Length);
            Assert.Equal(destinations.Count,
                destinations.Select(destination => destination.Id).Distinct().Count());
            Assert.Equal(destinations.Count,
                destinations.Select(destination => destination.Scene).Distinct().Count());
            Assert.All(destinations,
                destination => Assert.True(VanillaRouteGraph.ContainsScene(destination.Scene),
                    $"Free-navigation scene '{destination.Scene}' is not in the graph."));
        }

        [Fact]
        public void FreeNavigationCanRouteFromDirtmouthToCrossroadsStation()
        {
            VanillaRouteGraph.SetGameState(new FakeGameState());

            Assert.True(VanillaRouteGraph.TryGetNextDoor(
                "Town", "Crossroads_47", out string? door));
            Assert.Equal("bot1", door);
        }

        [Fact]
        public void CompletionChecklistUsesPersistentPlayerDataCounters()
        {
            CompletionChecklistSnapshot snapshot = CompletionChecklist.FromValues(
                charms: 38, maxHealthBase: 8, reserveSoulMaximum: 66,
                nailUpgrades: 3, currentEssence: 1200, spentEssence: 300);

            Assert.Equal(38, snapshot.Charms);
            Assert.Equal(8, snapshot.Masks);
            Assert.Equal(2, snapshot.Vessels);
            Assert.Equal(3, snapshot.NailUpgrades);
            Assert.Equal(1500, snapshot.Essence);
        }

        [Fact]
        public void DetailedCompletionChecklistAccountsForAll112PercentagePoints()
        {
            FakeGameState state = new FakeGameState
            {
                CharmsOwned = CompletionChecklist.TotalCharms,
                MaxHealthBase = CompletionChecklist.TotalMasks,
                SoulReserveMaximum = CompletionChecklist.TotalVessels * 33,
                NailUpgrades = CompletionChecklist.TotalNailUpgrades,
                CurrentEssence = CompletionChecklist.TotalEssence,
                CompletedPantheons = 4
            };
            foreach (string field in CompletionChecklist.ReferencedPlayerBools)
                state.Bools[field] = true;
            foreach (string field in CompletionChecklist.ReferencedPlayerInts)
                state.Ints[field] = 1;
            state.Ints["fireballLevel"] = 2;
            state.Ints["quakeLevel"] = 2;
            state.Ints["screamLevel"] = 2;

            CompletionChecklistSnapshot snapshot = CompletionChecklist.Read(state);

            Assert.Equal(CompletionChecklist.TotalPercentage, snapshot.Percentage);
            Assert.Equal(CompletionChecklist.TotalBosses, snapshot.Bosses);
            Assert.Equal(CompletionChecklist.TotalWarriorDreams, snapshot.WarriorDreams);
            Assert.Equal(CompletionChecklist.TotalEquipment, snapshot.Equipment);
            Assert.Equal(CompletionChecklist.TotalSpells, snapshot.Spells);
            Assert.Equal(CompletionChecklist.TotalNailArts, snapshot.NailArts);
            Assert.Equal(CompletionChecklist.TotalDreamers, snapshot.Dreamers);
            Assert.Equal(CompletionChecklist.TotalColosseum, snapshot.Colosseum);
            Assert.Equal(CompletionChecklist.TotalGrimmTroupe, snapshot.GrimmTroupe);
            Assert.Equal(CompletionChecklist.TotalHive, snapshot.Hive);
            Assert.Equal(CompletionChecklist.TotalGodhome, snapshot.Godhome);
            Assert.Equal(6, CompletionChecklist.Format(snapshot, true)
                .Split(new[] { Environment.NewLine }, StringSplitOptions.None).Length);
        }

        [Fact]
        public void SeerFinalWordsRequireThe2400EssenceReward()
        {
            RouteStep routeStep = Route("completion_112").Steps.Single(
                step => step.Id == "c25_awoken");
            RouteStep saveStep = Route("save_completion").Steps.Single(
                step => step.Id == "c25_awoken");

            Assert.Equal("dreamReward9", routeStep.Completion.PlayerBool);
            Assert.Equal("dreamReward9", saveStep.Completion.PlayerBool);
        }

        [Fact]
        public void ChecklistPlayerDataReferencesExistWithExpectedTypes()
        {
            Assert.Empty(CompletionChecklist.ValidatePlayerDataReferences());
        }

        [Fact]
        public void CompletionUsesVisitedSceneAndMemoizedStateCollections()
        {
            FakeGameState state = new FakeGameState();
            state.VisitedScenes.Add("Town");
            RouteCompletion completion = new RouteCompletion { Scene = "Town" };

            Assert.True(completion.IsComplete(state));
            Assert.False(new RouteCompletion { Scene = "Crossroads_01" }.IsComplete(state));
        }

        [Fact]
        public void SaveCompletionSelectsAvailableStepBeforeBlockedStep()
        {
            FakeGameState state = new FakeGameState();
            state.Bools["done"] = true;
            state.Bools["locked"] = false;
            RouteStep[] steps =
            {
                new RouteStep
                {
                    Id = "done",
                    Completion = new RouteCompletion { PlayerBool = "done" }
                },
                new RouteStep
                {
                    Id = "blocked",
                    Completion = new RouteCompletion { PlayerBool = "blockedDone" },
                    Prerequisites = new[]
                    {
                        new[] { PlayerDataPrerequisite.Bool("locked") }
                    }
                },
                new RouteStep
                {
                    Id = "available",
                    Completion = new RouteCompletion { PlayerBool = "availableDone" }
                }
            };

            Assert.Equal(2, SaveCompletionAnalyzer.FindNextStep(
                steps, Array.Empty<string>(), state));
            Assert.Equal(1, SaveCompletionAnalyzer.CountCompleted(steps, state));
        }

        [Fact]
        public void SaveCompletionFallsBackToDismissedOrBlockedStep()
        {
            FakeGameState state = new FakeGameState();
            state.Bools["locked"] = false;
            RouteStep blocked = new RouteStep
            {
                Id = "blocked",
                Completion = new RouteCompletion { PlayerBool = "done" },
                Prerequisites = new[]
                {
                    new[] { PlayerDataPrerequisite.Bool("locked") }
                }
            };

            Assert.Equal(0, SaveCompletionAnalyzer.FindNextStep(
                new List<RouteStep> { blocked }, new List<string> { "blocked" }, state));
        }

        [Fact]
        public void NavigationGraphInvalidatesCacheWhenAccessChanges()
        {
            FakeGameState blocked = new FakeGameState();
            blocked.Bools["hasKingsBrand"] = false;
            VanillaRouteGraph.SetGameState(blocked);
            Assert.False(VanillaRouteGraph.TryGetNextDoor(
                "Abyss_04", "Abyss_06_Core", out _));

            FakeGameState unlocked = new FakeGameState();
            unlocked.Bools["hasKingsBrand"] = true;
            VanillaRouteGraph.SetGameState(unlocked);
            Assert.True(VanillaRouteGraph.TryGetNextDoor(
                "Abyss_04", "Abyss_06_Core", out string? door));
            Assert.Equal("bot1", door);
        }

        [Fact]
        public void VersionFourProgressMigratesToRouteDictionary()
        {
            RouteProgress progress = new RouteProgress
            {
                DataVersion = 4,
                CurrentStep = 11,
                SpeedrunCurrentStep = 7,
                GrubCurrentStep = 23,
                StepByRoute = new Dictionary<string, int>()
            };

            progress.MigrateRouteDictionary();

            Assert.Equal(5, progress.DataVersion);
            Assert.Equal(11, progress.StepByRoute["completion_112"]);
            Assert.Equal(7, progress.StepByRoute["speedrun_5h"]);
            Assert.Equal(23, progress.StepByRoute["grubs_46"]);
        }

        [Fact]
        public void StoryGuideInitialScheduleSplitsAvailableAndBlockedGoals()
        {
            RoutePlan route = Route("story_guide");
            FakeGameState state = new FakeGameState();

            StoryGuideView view = StoryGuideView.Create(route,
                GoalScheduler.Schedule(route, state));

            Assert.Equal(14, view.TotalCount);
            Assert.Equal(10, view.Available.Count);
            Assert.Equal(4, view.Blocked.Count);
            Assert.Empty(view.ReachabilityMismatch);
            Assert.Empty(view.Deprioritized);
            Assert.Empty(view.Completed);
            Assert.Equal(0, view.CurrentStage);
            Assert.Equal("sg01_crossroads", view.Focus(0)!.StepId);
            Assert.Equal(10, view.FocusCandidates.Count);
            Assert.False(view.IsComplete);
        }

        [Fact]
        public void StoryGuideViewHidesCompletedGoalAndFollowsNextStage()
        {
            RoutePlan route = Route("story_guide");
            FakeGameState state = new FakeGameState();
            state.VisitedScenes.Add("Crossroads_01");

            StoryGuideView view = StoryGuideView.Create(route,
                GoalScheduler.Schedule(route, state));

            Assert.Equal(1, view.CompletedCount);
            Assert.Contains(view.Completed, goal => goal.StepId == "sg01_crossroads");
            Assert.DoesNotContain(view.FocusCandidates, goal => goal.StepId == "sg01_crossroads");
            Assert.Equal(3, view.CurrentStage);
            Assert.Equal("sg08_dream_nail", view.Focus(0)!.StepId);
        }

        [Fact]
        public void StoryGuideViewKeepsDreamersSideBySideAfterDreamNail()
        {
            RoutePlan route = Route("story_guide");
            FakeGameState state = new FakeGameState();
            state.VisitedScenes.Add("Crossroads_01");
            state.Bools["hasDreamNail"] = true;

            StoryGuideView view = StoryGuideView.Create(route,
                GoalScheduler.Schedule(route, state));

            string[] availableIds = view.Available.Select(goal => goal.StepId).ToArray();
            Assert.Contains("sg11_monomon", availableIds);
            Assert.Contains("sg12_herrah", availableIds);
            Assert.Contains(view.Blocked, goal => goal.StepId == "sg13_lurien");
            Assert.Contains(view.Blocked, goal => goal.StepId == "sg14_final_boss");
            Assert.Equal(4, view.CurrentStage);
            Assert.Equal("sg11_monomon", view.Focus(0)!.StepId);
        }

        [Fact]
        public void StoryGuideOptionalRouteSchedulesIndependently()
        {
            RoutePlan route = Route("story_guide_optional");
            FakeGameState state = new FakeGameState();

            StoryGuideView view = StoryGuideView.Create(route,
                GoalScheduler.Schedule(route, state));

            Assert.Equal(7, view.TotalCount);
            Assert.Equal(-1, view.CurrentStage);
            Assert.Equal("op01_false_knight", view.Focus(0)!.StepId);
            Assert.Contains(view.Available, goal => goal.StepId == "op02_kings_brand");
            Assert.Contains(view.Available, goal => goal.StepId == "op05_queen_fragment");
            Assert.Contains(view.Blocked, goal => goal.StepId == "op03_white_palace");
            Assert.Contains(view.Blocked, goal => goal.StepId == "op06_void_heart");
            Assert.DoesNotContain(view.Schedule.Goals,
                goal => goal.StepId.StartsWith("sg", StringComparison.Ordinal));
        }

        [Fact]
        public void SceneResolverEnforcesFrozenContractForStorySteps()
        {
            RoutePlan route = Route("story_guide_optional");
            SceneResolutionContract contract = route.SceneResolutionContract!;
            RouteStep op03 = route.Steps.Single(step => step.Id == "op03_white_palace");
            RouteStep op06 = route.Steps.Single(step => step.Id == "op06_void_heart");
            RouteStep op01 = route.Steps.Single(step => step.Id == "op01_false_knight");

            SceneResolutionResult op03Result = SceneResolver.Resolve(op03, contract);
            Assert.Equal(SceneResolutionDecision.DenyPrecise, op03Result.Decision);
            Assert.Null(op03Result.Scene);

            SceneResolutionResult op06Result = SceneResolver.Resolve(op06, contract);
            Assert.Equal(SceneResolutionDecision.RegionHintOnly, op06Result.Decision);
            Assert.Equal("Abyss_18", op06Result.Scene);

            // A legacy TargetScene alone never becomes a verified destination.
            SceneResolutionResult op01Result = SceneResolver.Resolve(op01, contract);
            Assert.Equal(SceneResolutionDecision.DenyPrecise, op01Result.Decision);
            Assert.Null(op01Result.Scene);
        }

        [Fact]
        public void StoryGuidePresentationListsSideBySideGoalsAndBlockedBucket()
        {
            RoutePlan route = Route("story_guide");
            StoryGuideView view = StoryGuideView.Create(route,
                GoalScheduler.Schedule(route, new FakeGameState()));

            string text = StoryGuidePresentation.BuildDetailText(view, view.Focus(0));

            Assert.Contains("同时可做", text);
            Assert.Contains("受阻：", text);
        }

        [Fact]
        public void StoryGuidePresentationUsesDynamicHintMapForOp06()
        {
            RoutePlan route = Route("story_guide_optional");
            FakeGameState state = new FakeGameState();
            state.Bools["visitedWhitePalace"] = true;
            state.Bools["gotKingFragment"] = true;
            state.Bools["gotQueenFragment"] = true;
            StoryGuideView view = StoryGuideView.Create(route,
                GoalScheduler.Schedule(route, state));
            GoalEvaluation op06 = view.Schedule.Goals.Single(goal => goal.StepId == "op06_void_heart");

            string text = StoryGuidePresentation.BuildDetailText(view, op06);

            Assert.Contains("王族凭证", text);
            Assert.Contains("护符栏装备", text);
        }

        [Fact]
        public void SceneResolverRequiresVerifiedStatusAndValidGoalScene()
        {
            SceneResolutionContract contract = Route("story_guide").SceneResolutionContract!;

            RouteStep verified = new RouteStep
            {
                Id = "t_verified",
                TargetSceneStatus = "Verified",
                GoalScene = "Room_Queen",
                TargetScene = "Abyss_18"
            };
            SceneResolutionResult verifiedResult = SceneResolver.Resolve(verified, contract);
            Assert.Equal(SceneResolutionDecision.PreciseNavigation, verifiedResult.Decision);
            Assert.Equal("Room_Queen", verifiedResult.Scene);

            RouteStep placeholder = new RouteStep
            {
                Id = "t_placeholder",
                TargetSceneStatus = "Verified",
                GoalScene = "Unverified_Placeholder",
                TargetScene = "Abyss_18"
            };
            Assert.Equal(SceneResolutionDecision.DenyPrecise,
                SceneResolver.Resolve(placeholder, contract).Decision);

            RouteStep missingStatus = new RouteStep
            {
                Id = "t_missing_status",
                TargetScene = "Abyss_18",
                AppScene = "Abyss_18"
            };
            Assert.Equal(SceneResolutionDecision.DenyPrecise,
                SceneResolver.Resolve(missingStatus, contract).Decision);

            RouteStep unknownStatus = new RouteStep
            {
                Id = "t_unknown_status",
                TargetSceneStatus = "Approved",
                GoalScene = "Room_Queen"
            };
            Assert.Equal(SceneResolutionDecision.DenyPrecise,
                SceneResolver.Resolve(unknownStatus, contract).Decision);

            RouteStep unknownScene = new RouteStep
            {
                Id = "t_unknown_scene",
                TargetSceneStatus = "Verified",
                GoalScene = "Not_A_Real_Scene"
            };
            Assert.Equal(SceneResolutionDecision.DenyPrecise,
                SceneResolver.Resolve(unknownScene, contract).Decision);

            RouteStep placeholderStart = new RouteStep
            {
                Id = "t_placeholder_start",
                TargetSceneStatus = "Unverified",
                GoalScene = "Unverified_X",
                NavigationStartScene = "Unverified_Start"
            };
            Assert.Equal(SceneResolutionDecision.DenyPrecise,
                SceneResolver.Resolve(placeholderStart, contract).Decision);
        }

        [Fact]
        public void DefaultGlobalSettingsUseAutomaticLanguageAndSelectEnglish()
        {
            RouteGlobalSettings defaults = new RouteGlobalSettings();
            Assert.Equal(0, defaults.Language);

            WithLanguageProbes(
                gameIsPortuguese: () => false,
                systemIsPortuguese: () => true,
                test: () =>
                {
                    LocalizationService.SetLanguage(defaults.Language);
                    Assert.True(LocalizationService.IsEnglish);
                    Assert.Equal("Language", LocalizationService.Text("language"));
                });
        }

        [Fact]
        public void AutomaticLanguageSelectsPortugueseOnlyForPortugueseGameLanguage()
        {
            bool gameIsPortuguese = true;
            WithLanguageProbes(
                gameIsPortuguese: () => gameIsPortuguese,
                systemIsPortuguese: () => false,
                test: () =>
                {
                    LocalizationService.SetLanguage(0);
                    Assert.False(LocalizationService.IsEnglish);
                    Assert.Equal("Idioma", LocalizationService.Text("language"));

                    gameIsPortuguese = false;
                    LocalizationService.SetLanguage(0);
                    Assert.True(LocalizationService.IsEnglish);
                    Assert.Equal("Language", LocalizationService.Text("language"));
                });
        }

        [Fact]
        public void AutomaticLanguageFallsBackToSystemLanguageWhenGameProbeUnavailable()
        {
            bool systemIsPortuguese = true;
            WithLanguageProbes(
                gameIsPortuguese: () => null,
                systemIsPortuguese: () => systemIsPortuguese,
                test: () =>
                {
                    LocalizationService.SetLanguage(0);
                    Assert.False(LocalizationService.IsEnglish);
                    Assert.Equal("Idioma", LocalizationService.Text("language"));

                    systemIsPortuguese = false;
                    LocalizationService.SetLanguage(0);
                    Assert.True(LocalizationService.IsEnglish);
                    Assert.Equal("Language", LocalizationService.Text("language"));
                });
        }

        [Fact]
        public void AutomaticLanguageFailsOpenToEnglishWhenSystemProbeThrows()
        {
            WithLanguageProbes(
                gameIsPortuguese: () => null,
                systemIsPortuguese: () => throw new InvalidOperationException("system probe"),
                test: () =>
                {
                    LocalizationService.SetLanguage(0);
                    Assert.True(LocalizationService.IsEnglish);
                    Assert.Equal("Language", LocalizationService.Text("language"));
                });
        }

        [Fact]
        public void ManualLanguageSelectionOverridesAutomaticProbes()
        {
            WithLanguageProbes(
                gameIsPortuguese: () => true,
                systemIsPortuguese: () => true,
                test: () =>
                {
                    LocalizationService.SetLanguage(2);
                    Assert.True(LocalizationService.IsEnglish);
                    Assert.Equal("Language", LocalizationService.Text("language"));

                    LocalizationService.SetLanguage(1);
                    Assert.False(LocalizationService.IsEnglish);
                    Assert.Equal("Idioma", LocalizationService.Text("language"));
                });
        }

        [Fact]
        public void SwitchingLanguageUpdatesInterfaceTextImmediately()
        {
            WithLanguageProbes(
                gameIsPortuguese: () => false,
                systemIsPortuguese: () => false,
                test: () =>
                {
                    LocalizationService.SetLanguage(1);
                    Assert.Equal("Idioma", LocalizationService.Text("language"));
                    LocalizationService.SetLanguage(2);
                    Assert.Equal("Language", LocalizationService.Text("language"));
                    LocalizationService.SetLanguage(0);
                    Assert.Equal("Language", LocalizationService.Text("language"));
                });
        }

        [Fact]
        public void LanguageValuesAreClamped()
        {
            bool gameIsPortuguese = true;
            WithLanguageProbes(
                gameIsPortuguese: () => gameIsPortuguese,
                systemIsPortuguese: () => true,
                test: () =>
                {
                    LocalizationService.SetLanguage(99);
                    Assert.True(LocalizationService.IsEnglish);
                    LocalizationService.SetLanguage(-5);
                    Assert.False(LocalizationService.IsEnglish);
                });
        }

        private static void WithLanguageProbes(Func<bool?> gameIsPortuguese,
            Func<bool> systemIsPortuguese, Action test)
        {
            Func<bool?> previousGame = LocalizationService.GameLanguageIsPortuguese;
            Func<bool> previousSystem = LocalizationService.SystemLanguageIsPortuguese;
            LocalizationService.GameLanguageIsPortuguese = gameIsPortuguese;
            LocalizationService.SystemLanguageIsPortuguese = systemIsPortuguese;
            try
            {
                test();
            }
            finally
            {
                LocalizationService.GameLanguageIsPortuguese = previousGame;
                LocalizationService.SystemLanguageIsPortuguese = previousSystem;
                // Restore the default automatic-language state for any test
                // that runs after this one.
                LocalizationService.SetLanguage(0);
            }
        }

        private static IEnumerable<(RoutePlan Route, RouteStep Step)> AllSteps()
        {
            return RouteCatalog.Routes.SelectMany(
                route => route.Steps.Select(step => (route, step)));
        }

        [Fact]
        public void OptionalReachableMismatchIsNotAvailableAndShowsBothDynamicHints()
        {
            RoutePlan route = Route("story_guide_optional");
            FakeGameState state = new FakeGameState();
            state.Bools["killedFalseKnight"] = true;
            state.Bools["gotKingFragment"] = true;
            state.Bools["gotQueenFragment"] = true;
            state.Bools["visitedWhitePalace"] = true;
            state.Bools["dreamNailUpgraded"] = true;
            state.Bools["hasDoubleJump"] = true;
            state.Bools["hasKingsBrand"] = false;
            state.Bools["equippedCharm_36"] = false;
            state.Bools["gotShadeCharm"] = false;

            StoryGuideView view = StoryGuideView.Create(route,
                GoalScheduler.Schedule(route, state));

            GoalEvaluation op06 = view.ReachabilityMismatch.Single(
                goal => goal.StepId == "op06_void_heart");
            Assert.DoesNotContain(view.Available,
                goal => goal.StepId == "op06_void_heart");
            Assert.DoesNotContain(view.FocusCandidates,
                goal => goal.StepId == "op06_void_heart");
            Assert.DoesNotContain(view.Completed,
                goal => goal.StepId == "op06_void_heart");

            string focused = StoryGuidePresentation.BuildDetailText(view, op06);
            Assert.Contains("王族凭证", focused);
            Assert.Contains("护符栏装备", focused);
            Assert.Contains("；", focused);
            Assert.DoesNotContain(op06.StepId, focused);
        }

        [Fact]
        public void DreamNailMovesGoalsToDeprioritizedWithoutLeavingAvailable()
        {
            RoutePlan route = Route("story_guide");
            FakeGameState state = new FakeGameState();
            state.Bools["hasDreamNail"] = true;

            StoryGuideView view = StoryGuideView.Create(route,
                GoalScheduler.Schedule(route, state));

            GoalEvaluation soulMaster = view.Deprioritized.Single(
                goal => goal.StepId == "sg06_soul_master");
            Assert.Equal(GoalState.Deprioritized, soulMaster.State);
            Assert.DoesNotContain(view.Available,
                goal => goal.StepId == "sg06_soul_master");
            Assert.All(view.FocusCandidates,
                goal => Assert.Equal(GoalState.Available, goal.State));

            string text = StoryGuidePresentation.BuildDetailText(view, view.Focus(0));
            Assert.Contains("次要：", text);
            RouteStep step = view.StepOf(soulMaster)!;
            Assert.Contains(LocalizationService.StepTitle(step), text);
        }

        [Fact]
        public void StoryGuideCompletesWithDreamersAndFinalBossButOptionalRouteStaysOpen()
        {
            RoutePlan route = Route("story_guide");
            FakeGameState state = new FakeGameState();
            state.VisitedScenes.Add("Crossroads_01");
            state.Bools["hasDreamNail"] = true;
            state.Bools["monomonDefeated"] = true;
            state.Bools["hegemolDefeated"] = true;
            state.Bools["lurienDefeated"] = true;
            state.Bools["killedFinalBoss"] = true;

            StoryGuideView view = StoryGuideView.Create(route,
                GoalScheduler.Schedule(route, state));

            Assert.True(view.IsComplete);
            Assert.Empty(view.Available);
            Assert.Empty(view.Blocked);
            Assert.Empty(view.ReachabilityMismatch);
            Assert.Empty(view.FocusCandidates);
            Assert.Null(view.Focus(0));
            Assert.Equal(6, view.CompletedCount);
            Assert.NotEmpty(view.Deprioritized);

            string text = StoryGuidePresentation.BuildDetailText(view, null);
            Assert.DoesNotContain("同时可做", text);
            Assert.DoesNotContain("受阻：", text);

            RoutePlan optional = Route("story_guide_optional");
            StoryGuideView optionalView = StoryGuideView.Create(optional,
                GoalScheduler.Schedule(optional, state));
            Assert.False(optionalView.IsComplete);
        }

        [Fact]
        public void ProgressAndGlobalSettingsRoundTripThroughJson()
        {
            RouteProgress progress = new RouteProgress { DataVersion = 5, Visible = true };
            progress.StepByRoute["completion_112"] = 37;
            progress.StepByRoute["save_completion"] = 2;
            progress.SaveCompletionDismissedStepIds.Add("crossroads_station");

            string progressJson = Newtonsoft.Json.JsonConvert.SerializeObject(progress);
            RouteProgress loadedProgress =
                Newtonsoft.Json.JsonConvert.DeserializeObject<RouteProgress>(progressJson)!;

            Assert.Equal(5, loadedProgress.DataVersion);
            Assert.Equal(37, loadedProgress.StepByRoute["completion_112"]);
            Assert.Equal(2, loadedProgress.StepByRoute["save_completion"]);
            Assert.Single(loadedProgress.SaveCompletionDismissedStepIds);
            Assert.Equal("crossroads_station",
                loadedProgress.SaveCompletionDismissedStepIds[0]);
            Assert.DoesNotContain("story_guide", loadedProgress.StepByRoute.Keys);
            Assert.DoesNotContain("story_guide_optional", loadedProgress.StepByRoute.Keys);

            RouteGlobalSettings settings = new RouteGlobalSettings
            {
                ActiveRoute = 4,
                Language = 2,
                UiSize = 0,
                FreeNavigationEnabled = false
            };
            string settingsJson = Newtonsoft.Json.JsonConvert.SerializeObject(settings);
            // Simulates customised key bindings persisted by the API, using the
            // same numeric KeyCode values without naming UnityEngine types here.
            string customBindings = settingsJson
                .Replace("\"ToggleHudKey\":287", "\"ToggleHudKey\":296")
                .Replace("\"PreviousStepKey\":288", "\"PreviousStepKey\":282")
                .Replace("\"NextStepKey\":289", "\"NextStepKey\":283");
            Assert.NotEqual(settingsJson, customBindings);

            RouteGlobalSettings loadedSettings =
                Newtonsoft.Json.JsonConvert.DeserializeObject<RouteGlobalSettings>(customBindings)!;

            Assert.Equal(4, loadedSettings.ActiveRoute);
            Assert.Equal(2, loadedSettings.Language);
            Assert.Equal(0, loadedSettings.UiSize);
            Assert.False(loadedSettings.FreeNavigationEnabled);
            Assert.Equal(customBindings,
                Newtonsoft.Json.JsonConvert.SerializeObject(loadedSettings));
        }

        private static RoutePlan Route(string id) =>
            RouteCatalog.Routes.Single(route => route.Id == id);

        private static HashSet<string> ReadLocalizationIds(string fileName)
        {
            string path = Path.Combine(AssetsDirectory, fileName);
            Assert.True(File.Exists(path), $"Missing localization file '{path}'.");

            return new HashSet<string>(
                File.ReadAllLines(path)
                    .Where(line => line.Length > 0 && !line.StartsWith("#", StringComparison.Ordinal))
                    .Select(line => line.Split(LocalizationSeparator, 2)[0]),
                StringComparer.Ordinal);
        }

        private static HashSet<string> ReadUiLocalizationKeys(string fileName)
        {
            return new HashSet<string>(
                File.ReadAllLines(Path.Combine(AssetsDirectory, fileName))
                    .Where(line => line.StartsWith("@", StringComparison.Ordinal))
                    .Select(line => line.Split(LocalizationSeparator, 2)[0].Substring(1)),
                StringComparer.Ordinal);
        }

        private sealed class FakeGameState : IGameState
        {
            public Dictionary<string, bool> Bools { get; } =
                new Dictionary<string, bool>(StringComparer.Ordinal);
            public Dictionary<string, int> Ints { get; } =
                new Dictionary<string, int>(StringComparer.Ordinal);
            public HashSet<string> VisitedScenes { get; } =
                new HashSet<string>(StringComparer.Ordinal);
            public HashSet<string> RescuedGrubs { get; } =
                new HashSet<string>(StringComparer.Ordinal);
            public string SceneName { get; set; } = string.Empty;
            public bool AtBench { get; set; }
            public string RespawnScene { get; set; } = string.Empty;
            public int RelicCount { get; set; }
            public int CompletedPantheons { get; set; }
            public int GrubsCollected { get; set; }
            public int GrubSceneCount => RescuedGrubs.Count;
            public int CharmsOwned { get; set; }
            public int MaxHealthBase { get; set; }
            public int SoulReserveMaximum { get; set; }
            public int NailUpgrades { get; set; }
            public int CurrentEssence { get; set; }
            public int SpentEssence { get; set; }

            public bool GetBool(string field) =>
                Bools.TryGetValue(field, out bool value) && value;
            public int GetInt(string field) =>
                Ints.TryGetValue(field, out int value) ? value : 0;
            public bool HasVisitedScene(string scene) => VisitedScenes.Contains(scene);
            public bool HasRescuedGrub(string scene) => RescuedGrubs.Contains(scene);
        }
    }
}
