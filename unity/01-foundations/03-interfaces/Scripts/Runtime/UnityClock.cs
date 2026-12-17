using UnityEngine;

namespace Code101.Interfaces
{
    /// <summary>The game clock: scaled time from the start of the current frame.</summary>
    public sealed class UnityClock : IClock
    {
        public double Now => Time.timeAsDouble;
    }
}
