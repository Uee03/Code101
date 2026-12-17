namespace Code101.Coroutines
{
    /// <summary>Which clock a timer helper measures.</summary>
    public enum TimeMode
    {
        /// <summary>Follows <c>Time.timeScale</c>: stops while the game is paused.</summary>
        Scaled,

        /// <summary>Ignores <c>Time.timeScale</c>: keeps running while the game is paused or in hit stop.</summary>
        Unscaled,
    }
}
