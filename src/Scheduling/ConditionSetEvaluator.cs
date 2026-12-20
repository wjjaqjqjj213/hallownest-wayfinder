using System;
using System.Collections.Generic;

namespace HallownestWayfinder
{
    /// <summary>
    /// Evaluates a condition set using the frozen OR-of-AND contract:
    /// outer branches are OR, each branch is AND, and a flat array is already
    /// normalized into a single branch by the data-layer OrAndConverter.
    /// </summary>
    public static class ConditionSetEvaluator
    {
        public static ConditionEvaluationResult Evaluate(
            PlayerDataPrerequisite[][]? branches, IGameState? state)
        {
            List<ConditionDiagnostic> diagnostics = new List<ConditionDiagnostic>();
            List<string> unsatisfiedFields = new List<string>();
            if (branches == null || branches.Length == 0)
            {
                return new ConditionEvaluationResult
                {
                    IsSatisfied = true,
                    Shape = ConditionSetShape.Unconfigured,
                    BranchCount = 0,
                    EmptyBranchCount = 0,
                    Diagnostics = diagnostics
                };
            }

            bool hasEmptyBranch = false;
            bool satisfied = false;
            int emptyBranchCount = 0;

            for (int branchIndex = 0; branchIndex < branches.Length; branchIndex++)
            {
                PlayerDataPrerequisite[]? branch = branches[branchIndex];
                if (branch == null)
                {
                    diagnostics.Add(new ConditionDiagnostic
                    {
                        BranchIndex = branchIndex,
                        ConditionIndex = -1,
                        Kind = ConditionDiagnosticKind.InvalidCondition,
                        Message = "Condition branch is null."
                    });
                    continue;
                }

                if (branch.Length == 0)
                {
                    hasEmptyBranch = true;
                    emptyBranchCount++;
                    satisfied = true;
                    continue;
                }

                bool branchSatisfied = true;
                for (int conditionIndex = 0;
                    conditionIndex < branch.Length; conditionIndex++)
                {
                    PlayerDataPrerequisite? condition = branch[conditionIndex];
                    if (!EvaluateCondition(condition, state,
                        branchIndex, conditionIndex, diagnostics))
                    {
                        branchSatisfied = false;
                        string? field = condition == null ? null :
                            !string.IsNullOrEmpty(condition.PlayerBool)
                                ? condition.PlayerBool
                                : condition.PlayerInt;
                        if (!string.IsNullOrEmpty(field))
                            unsatisfiedFields.Add(field!);
                    }
                }

                if (branchSatisfied) satisfied = true;
            }

            return new ConditionEvaluationResult
            {
                IsSatisfied = satisfied,
                Shape = hasEmptyBranch
                    ? ConditionSetShape.EmptyAndBranch
                    : ConditionSetShape.ConfiguredBranches,
                BranchCount = branches.Length,
                EmptyBranchCount = emptyBranchCount,
                Diagnostics = diagnostics,
                UnsatisfiedFields = unsatisfiedFields
            };
        }

        private static bool EvaluateCondition(PlayerDataPrerequisite? condition,
            IGameState? state, int branchIndex, int conditionIndex,
            List<ConditionDiagnostic> diagnostics)
        {
            if (condition == null)
            {
                diagnostics.Add(InvalidCondition(branchIndex, conditionIndex,
                    null, "Condition entry is null."));
                return false;
            }

            string? playerBool = condition.PlayerBool;
            string? playerInt = condition.PlayerInt;
            bool hasBool = !string.IsNullOrEmpty(playerBool);
            bool hasInt = !string.IsNullOrEmpty(playerInt);

            if (hasBool && hasInt)
            {
                diagnostics.Add(InvalidCondition(branchIndex, conditionIndex,
                    playerBool, "A condition cannot specify both PlayerBool and PlayerInt."));
                return false;
            }

            if (!hasBool && !hasInt)
            {
                diagnostics.Add(InvalidCondition(branchIndex, conditionIndex,
                    null, "A condition must specify PlayerBool or PlayerInt."));
                return false;
            }

            if (state == null)
            {
                diagnostics.Add(new ConditionDiagnostic
                {
                    BranchIndex = branchIndex,
                    ConditionIndex = conditionIndex,
                    Field = hasBool ? playerBool : playerInt,
                    Kind = ConditionDiagnosticKind.EvaluationError,
                    Message = "Game state is null."
                });
                return false;
            }

            string field = hasBool ? playerBool! : playerInt!;
            try
            {
                if (hasBool)
                    return state.GetBool(field);
                return state.GetInt(field) >= condition.Minimum;
            }
            catch (Exception exception)
            {
                diagnostics.Add(new ConditionDiagnostic
                {
                    BranchIndex = branchIndex,
                    ConditionIndex = conditionIndex,
                    Field = field,
                    Kind = ConditionDiagnosticKind.UnknownField,
                    Message = "Failed to read PlayerData field '" + field + "': " +
                        exception.GetType().Name + ": " + exception.Message
                });
                return false;
            }
        }

        private static ConditionDiagnostic InvalidCondition(int branchIndex,
            int conditionIndex, string? field, string message)
        {
            return new ConditionDiagnostic
            {
                BranchIndex = branchIndex,
                ConditionIndex = conditionIndex,
                Field = field,
                Kind = ConditionDiagnosticKind.InvalidCondition,
                Message = message
            };
        }
    }
}
