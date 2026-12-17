namespace Code101.Interfaces
{
    /// <summary>A time source. Plain C# rules read time from here instead of from UnityEngine.Time.</summary>
    public interface IClock
    {
        /// <summary>Seconds since some fixed start. Never goes backwards.</summary>
        double Now { get; }
    }
}
