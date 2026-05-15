using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ScoreManager : PersistentSingleton<ScoreManager>
{
    public int Score => score;

    int score;

    public void ResetScore()
    {
        score = 0;
        ScoreDisplay.UpdateText(score);
    }

    public void AddScore(int scorePoint)
    {
        score += scorePoint;
        ScoreDisplay.UpdateText(score);
    }

    [System.Serializable] public class PlayerScore
    {
        public int score;
        public string playerName;
        public PlayerScore(string playerName, int score)
        {
            this.playerName = playerName;
            this.score = score;
        }
    }

    [System.Serializable]public class PlayerScoreData
    {
        public List<PlayerScore> playerScores = new List<PlayerScore>();
    }

    readonly string SaveFileName = "playerScores.json";
    string playerName = "DefaultPlayer";

    public bool HasNewHighScore => score > LoadPlayerScoreData().playerScores[9].score;
    public void SetPlayerName(string newName)
    {
        playerName = newName;
    }

    public void SavePlayerScoreData()
    {
        var playerScoreData = LoadPlayerScoreData();

        playerScoreData.playerScores.Add(new PlayerScore(playerName, score));
        playerScoreData.playerScores.Sort((x, y) => y.score.CompareTo(x.score));

        SaveSystem.Save(SaveFileName, playerScoreData);
    }

    public PlayerScoreData LoadPlayerScoreData()
    {
        var playerScoreData = new PlayerScoreData();

        if (SaveSystem.SaveFileExists(SaveFileName))
        {
            playerScoreData = SaveSystem.Load<PlayerScoreData>(SaveFileName);
        }
        else
        {
            while (playerScoreData.playerScores.Count < 10)
            {
                playerScoreData.playerScores.Add(new PlayerScore("DefaultPlayer", 0));
            }

            SaveSystem.Save(SaveFileName, playerScoreData);
        }

        return playerScoreData;
    }

}
