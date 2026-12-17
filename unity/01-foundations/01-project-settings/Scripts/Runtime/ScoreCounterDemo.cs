using UnityEngine;

namespace Code101.ProjectSetup
{
    /// <summary>
    /// Adds points to <see cref="ScoreCounter"/> once per Play Mode session and logs the result.
    /// With the reset in place the log always says 1, even with Domain Reload disabled.
    /// </summary>
    public sealed class ScoreCounterDemo : MonoBehaviour
    {
        [SerializeField, Min(1)] private int _pointsPerRun = 1;

        private void OnEnable()
        {
            ScoreCounter.ScoreChanged += HandleScoreChanged;
        }

        private void OnDisable()
        {
            ScoreCounter.ScoreChanged -= HandleScoreChanged;
        }

        private void Start()
        {
            ScoreCounter.Add(_pointsPerRun);
        }

        private void HandleScoreChanged(int score)
        {
            int resets = StaticStateReset.RegisteredCount;
            Debug.Log($"Code101 ScoreCounterDemo: score is {score}. Resets registered: {resets}.");
        }
    }
}
