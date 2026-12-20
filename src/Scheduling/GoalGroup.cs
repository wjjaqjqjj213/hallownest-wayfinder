using System;
using System.Collections.Generic;

namespace HallownestWayfinder
{
    public sealed class GoalGroup
    {
        public string Id { get; set; } = string.Empty;
        public IReadOnlyList<GoalEvaluation> Goals { get; set; } =
            Array.Empty<GoalEvaluation>();
    }
}
