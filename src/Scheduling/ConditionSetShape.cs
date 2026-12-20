namespace HallownestWayfinder
{
    /// <summary>
    /// Structural classification of a serialized OR-of-AND condition set.
    /// Unconfigured and an empty AND branch both avoid blocking, but they are
    /// kept distinct so callers can tell "no condition configured" apart from
    /// "a configured branch that is always true".
    /// </summary>
    public enum ConditionSetShape
    {
        Unconfigured,
        EmptyAndBranch,
        ConfiguredBranches
    }
}
