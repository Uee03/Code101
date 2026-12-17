using System;

namespace Code101.Saving
{
    /// <summary>
    /// Frozen copy of <see cref="GameProgress"/> as it looked at schema 1, before <c>Score</c> was renamed to
    /// <c>HighScore</c>. Keep it unchanged for as long as schema 1 files may exist; it is only used by the migration.
    /// </summary>
    [Serializable]
    [SaveSchemaVersion(1)]
    public sealed class GameProgressV1
    {
        public int Score;
        public int GamesPlayed;
    }
}
