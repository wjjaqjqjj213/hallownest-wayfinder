using System;
using System.Collections.Generic;

namespace HallownestWayfinder
{
    public sealed class ScheduleResult
    {
        public string RouteId { get; set; } = string.Empty;
        public IReadOnlyList<GoalEvaluation> Goals { get; set; } =
            Array.Empty<GoalEvaluation>();
        public IReadOnlyList<GoalGroup> Groups { get; set; } =
            Array.Empty<GoalGroup>();
        public int CurrentStage { get; set; } = -1;
    }
}
