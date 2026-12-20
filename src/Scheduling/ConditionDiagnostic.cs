namespace HallownestWayfinder
{
    public sealed class ConditionDiagnostic
    {
        public int BranchIndex { get; set; } = -1;
        public int ConditionIndex { get; set; } = -1;
        public string? Field { get; set; }
        public ConditionDiagnosticKind Kind { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
