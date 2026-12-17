using System;

namespace Code101.ProjectSetup
{
    /// <summary>
    /// Sample of a class that keeps static state and registers a reset with <see cref="StaticStateReset"/>.
    /// Without the reset, the score and the subscribers would leak into the next Play Mode session
    /// when Domain Reload is disabled.
    /// </summary>
    public static class ScoreCounter
    {
        private static int _score;

        /// <summary>Current score in this Play Mode session.</summary>
        public static int Score => _score;

        /// <summary>Raised with the new score after every change.</summary>
        public static event Action<int> ScoreChanged;

        // Runs once per domain, the first time the class is touched.
        static ScoreCounter()
        {
            StaticStateReset.Register(Reset);
        }

        /// <summary>Adds points and raises <see cref="ScoreChanged"/>.</summary>
        /// <param name="points">Points to add.</param>
        public static void Add(int points)
        {
            _score += points;
            ScoreChanged?.Invoke(_score);
        }

        private static void Reset()
        {
            _score = 0;
            ScoreChanged = null;
        }
    }
}
