namespace HallownestWayfinder
{
    /// <summary>
    /// The closed six-state set defined by the frozen v3.4.4 scheduling model.
    /// Members are declared in evaluation-priority order:
    /// Completed &gt; Superseded &gt; Blocked &gt; ReachableMismatch &gt; Deprioritized &gt; Available.
    /// Diagnostics never introduce another state.
    /// </summary>
    public enum GoalState
    {
        Completed,
        Superseded,
        Blocked,
        ReachableMismatch,
        Deprioritized,
        Available
    }
}
