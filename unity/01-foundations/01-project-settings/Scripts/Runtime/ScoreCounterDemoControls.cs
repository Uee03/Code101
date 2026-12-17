using UnityEngine;

namespace Code101.ProjectSetup
{
    /// <summary>
    /// Connects <see cref="ScoreCounter"/> to <see cref="ProjectSetupDemoPanel"/>: a button that adds a point
    /// and a status line that shows the score and the number of registered resets.
    /// </summary>
    [RequireComponent(typeof(ProjectSetupDemoPanel))]
    public sealed class ScoreCounterDemoControls : MonoBehaviour
    {
        private ProjectSetupDemoPanel _panel;

        private void Awake()
        {
            _panel = GetComponent<ProjectSetupDemoPanel>();
            _panel.AddButton("Add 1 point", AddPoint);
            _panel.AddButton("Log score to Console", LogScore);
        }

        private void OnEnable()
        {
            ScoreCounter.ScoreChanged += HandleScoreChanged;
            HandleScoreChanged(ScoreCounter.Score);
        }

        private void OnDisable()
        {
            ScoreCounter.ScoreChanged -= HandleScoreChanged;
        }

        private static void AddPoint()
        {
            ScoreCounter.Add(1);
        }

        private static void LogScore()
        {
            Debug.Log($"Code101 ScoreCounterDemoControls: score is {ScoreCounter.Score}.");
        }

        private void HandleScoreChanged(int score)
        {
            _panel.SetStatus($"Score: {score}    Resets registered: {StaticStateReset.RegisteredCount}");
        }
    }
}
