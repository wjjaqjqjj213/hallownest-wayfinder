using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace HallownestWayfinder.Tests
{
    /// <summary>
    /// D2-B2 design review: per stage 3/4 decision D3 the F8/F7 focus cycles
    /// Available goals while any exist; only when no Available goal remains
    /// does the focus fall back to Blocked / ReachableMismatch / Deprioritized.
    /// Blocked goals are still listed in the HUD bucket and their BlockHint is
    /// shown when they hold the fallback focus.
    /// </summary>
    public sealed class StoryGuideFocusTests
    {
        [Fact]
        public void StoryGuideFocusOnlyCyclesAvailableGoalsWhileAnyExist()
        {
            RoutePlan route = Route("story_guide");
            StoryGuideView view = StoryGuideView.Create(route,
                GoalScheduler.Schedule(route, new FakeGameState()));

            Assert.Equal(view.Available.Count, view.FocusCandidates.Count);
            Assert.All(view.FocusCandidates,
                goal => Assert.Equal(GoalState.Available, goal.State));
            Assert.DoesNotContain(view.FocusCandidates,
                goal => goal.State == GoalState.Blocked);
            Assert.Equal(10, view.FocusCandidates.Count);
            Assert.Equal(view.FocusCandidates[0].StepId,
                view.Focus(view.FocusCandidates.Count)!.StepId);
            Assert.Equal(view.FocusCandidates[view.FocusCandidates.Count - 1].StepId,
                view.Focus(-1)!.StepId);
        }

        [Fact]
        public void StoryGuideFocusFallsBackToBlockedThenShowsBlockHint()
        {
            RouteStep blockedA = BlockedStep("blocked_a", "第一处封印",
                "需要一件能窥探梦境的器物。");
            RouteStep blockedB = BlockedStep("blocked_b", "第二处封印",
                "需要先越过前面的阻碍。");
            RoutePlan route = SyntheticStoryRoute(blockedA, blockedB);

            StoryGuideView view = StoryGuideView.Create(route,
                GoalScheduler.Schedule(route, new FakeGameState()));

            Assert.Empty(view.Available);
            Assert.Equal(2, view.Blocked.Count);
            Assert.False(view.IsComplete);
            Assert.Equal(2, view.FocusCandidates.Count);
            Assert.All(view.FocusCandidates,
                goal => Assert.Equal(GoalState.Blocked, goal.State));
            Assert.Equal("blocked_a", view.Focus(0)!.StepId);
            Assert.Equal("blocked_b", view.Focus(1)!.StepId);
            Assert.Equal("blocked_a", view.Focus(2)!.StepId);
            Assert.Equal("blocked_b", view.Focus(-1)!.StepId);

            string focused = StoryGuidePresentation.BuildDetailText(view, view.Focus(0));
            Assert.Contains("需要一件能窥探梦境的器物。", focused);
            Assert.Contains("受阻：", focused);
            Assert.Contains("第二处封印", focused);

            string unfocused = StoryGuidePresentation.BuildDetailText(view, null);
            Assert.Contains("第一处封印", unfocused);
            Assert.Contains("第二处封印", unfocused);
        }

        [Fact]
        public void StoryGuideNeverFocusesBlockedWhileAvailableRemains()
        {
            RouteStep availableA = new RouteStep
            {
                Id = "avail_a",
                Kind = "required",
                NoSpoilerTitle = "可做甲",
                Completion = new RouteCompletion { PlayerBool = "done_a" }
            };
            RouteStep availableB = new RouteStep
            {
                Id = "avail_b",
                Kind = "recommended",
                NoSpoilerTitle = "可做乙",
                Completion = new RouteCompletion { PlayerBool = "done_b" }
            };
            RouteStep blocked = BlockedStep("blocked_c", "受阻丙",
                "需要一件能窥探梦境的器物。");
            RoutePlan route = SyntheticStoryRoute(availableA, availableB, blocked);

            StoryGuideView view = StoryGuideView.Create(route,
                GoalScheduler.Schedule(route, new FakeGameState()));

            Assert.Equal(2, view.Available.Count);
            Assert.Single(view.Blocked);
            Assert.Equal(2, view.FocusCandidates.Count);
            Assert.DoesNotContain(view.FocusCandidates,
                goal => goal.StepId == "blocked_c");

            string text = StoryGuidePresentation.BuildDetailText(view, view.Focus(0));
            Assert.Contains("同时可做", text);
            Assert.Contains("可做乙", text);
            Assert.Contains("受阻：", text);
            Assert.Contains("受阻丙", text);
            Assert.DoesNotContain("需要一件能窥探梦境的器物。", text);
        }

        private static RoutePlan Route(string id) =>
            RouteCatalog.Routes.Single(route => route.Id == id);

        private static RouteStep BlockedStep(string id, string title, string blockHint)
        {
            return new RouteStep
            {
                Id = id,
                Kind = "required",
                NoSpoilerTitle = title,
                BlockHint = blockHint,
                Completion = new RouteCompletion { PlayerBool = "done_" + id },
                Prerequisites = new[]
                {
                    new[] { PlayerDataPrerequisite.Bool("gate_open") }
                }
            };
        }

        private static RoutePlan SyntheticStoryRoute(params RouteStep[] steps)
        {
            return new RoutePlan
            {
                Id = "story_guide",
                Name = "Synthetic",
                EnglishName = "Synthetic",
                Steps = steps
            };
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
