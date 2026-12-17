using System;

namespace Code101.Saving
{
    /// <summary>
    /// Sample save model: a plain serializable class, not a MonoBehaviour. The public field names are the keys in
    /// the file. Schema 2 renamed <c>Score</c> to <c>HighScore</c>; see <see cref="GameProgressV1ToV2Migration"/>.
    /// </summary>
    [Serializable]
    [SaveSchemaVersion(2)]
    public sealed class GameProgress
    {
        public int HighScore;
        public int GamesPlayed;
    }
}
