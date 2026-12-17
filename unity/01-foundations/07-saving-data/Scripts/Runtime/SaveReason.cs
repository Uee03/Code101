namespace Code101.Saving
{
    /// <summary>Why <see cref="AutoSaveTrigger"/> asked for a save.</summary>
    public enum SaveReason
    {
        Interval,
        Manual,
        Pause,
        FocusLost,
        Quit,
    }
}
