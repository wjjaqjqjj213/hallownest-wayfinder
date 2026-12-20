using System;
using System.Collections.Generic;

namespace HallownestWayfinder
{
    public sealed class GoalEvaluation
    {
        public string StepId { get; set; } = string.Empty;
        public string? Kind { get; set; }
        public string? Group { get; set; }
        public int Stage { get; set; }
        public bool HasStage { get; set; } = true;
        public GoalState State { get; set; }
        public ConditionEvaluationResult Prerequisites { get; set; } =
            new ConditionEvaluationResult();
        public ConditionEvaluationResult Reachability { get; set; } =
            new ConditionEvaluationResult();
        public ConditionEvaluationResult ActivationRequirements { get; set; } =
            new ConditionEvaluationResult();
        public IReadOnlyList<ConditionDiagnostic> CompletionDiagnostics { get; set; } =
            Array.Empty<ConditionDiagnostic>();
        public IReadOnlyList<ConditionDiagnostic> MarkerDiagnostics { get; set; } =
            Array.Empty<ConditionDiagnostic>();
    }
}
