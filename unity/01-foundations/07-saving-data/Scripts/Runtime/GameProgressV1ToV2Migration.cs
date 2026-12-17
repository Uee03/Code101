using UnityEngine;

namespace Code101.Saving
{
    /// <summary>Worked example: schema 1 stored <c>Score</c>, schema 2 stores it as <c>HighScore</c>.</summary>
    public sealed class GameProgressV1ToV2Migration : ISaveMigration
    {
        public int From => 1;

        public int To => 2;

        public string Migrate(string payloadJson)
        {
            GameProgressV1 old = JsonUtility.FromJson<GameProgressV1>(payloadJson);
            GameProgress upgraded = new()
            {
                HighScore = old.Score,
                GamesPlayed = old.GamesPlayed,
            };
            return JsonUtility.ToJson(upgraded);
        }
    }
}
