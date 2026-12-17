using System;

namespace Code101.Interfaces
{
    /// <summary>A clock that only moves when told to. Use it in tests so time-based rules are deterministic.</summary>
    public sealed class ManualClock : IClock
    {
        public double Now { get; private set; }

        public void Advance(double seconds)
        {
            if (seconds < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), "A clock cannot go backwards.");
            }

            Now += seconds;
        }
    }
}
