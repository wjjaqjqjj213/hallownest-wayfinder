using System;
using System.Collections.Generic;

namespace HallownestWayfinder
{
    /// <summary>
    /// Result of evaluating one OR-of-AND field
    /// (Prerequisites, Reachability or ActivationRequirements).
    /// </summary>
    public sealed class ConditionEvaluationResult
    {
        public bool IsSatisfied { get; set; } = true;
        public ConditionSetShape Shape { get; set; } = ConditionSetShape.Unconfigured;
        public int BranchCount { get; set; }
        public int EmptyBranchCount { get; set; }
        public IReadOnlyList<ConditionDiagnostic> Diagnostics { get; set; } =
            Array.Empty<ConditionDiagnostic>();

        /// <summary>
        /// Field names of conditions that evaluated false (satisfied conditions
        /// and unknown fields are listed separately in Diagnostics. Used only
        /// for player-facing hints; it never changes IsSatisfied.
        /// </summary>
        public IReadOnlyList<string> UnsatisfiedFields { get; set; } =
            Array.Empty<string>();

        public bool HasUnknownCondition
        {
            get
            {
                for (int index = 0; index < Diagnostics.Count; index++)
                {
                    if (Diagnostics[index].Kind == ConditionDiagnosticKind.UnknownField)
                        return true;
                }
                return false;
            }
        }

        public bool HasDiagnostics
        {
            get { return Diagnostics.Count > 0; }
        }
    }
}
