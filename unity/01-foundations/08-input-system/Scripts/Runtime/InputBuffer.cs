namespace Code101.Inputs
{
    /// <summary>
    /// Remembers one recent press for a short window so a press that comes slightly too early still counts.
    /// Time is passed in, so the class has no Unity dependency and can be tested with fake times.
    /// </summary>
    public sealed class InputBuffer
    {
        /// <summary>Default window in seconds, about seven frames at 60 fps.</summary>
        public const float DefaultWindowSeconds = 0.12f;

        private float _windowSeconds;
        private float _pressedAt = float.NegativeInfinity;

        /// <summary>Creates a buffer with the given window. Negative values become zero.</summary>
        public InputBuffer(float windowSeconds = DefaultWindowSeconds)
        {
            WindowSeconds = windowSeconds;
        }

        /// <summary>How long a press stays usable, in seconds. Never negative.</summary>
        public float WindowSeconds
        {
            get => _windowSeconds;
            set => _windowSeconds = value < 0f ? 0f : value;
        }

        /// <summary>Records a press at <paramref name="now"/>. A newer press replaces the older one.</summary>
        public void Press(float now)
        {
            _pressedAt = now;
        }

        /// <summary>True when a press is inside the window ending at <paramref name="now"/>. Keeps the press.</summary>
        public bool Peek(float now)
        {
            return now - _pressedAt <= _windowSeconds;
        }

        /// <summary>True when a press is inside the window; the press is then used up so it counts once.</summary>
        public bool Consume(float now)
        {
            if (!Peek(now))
            {
                return false;
            }

            Clear();
            return true;
        }

        /// <summary>Forgets any stored press, for example after a respawn or a scene change.</summary>
        public void Clear()
        {
            _pressedAt = float.NegativeInfinity;
        }
    }
}
