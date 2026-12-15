using System;
using System.IO;
using System.Text;
using UnityEngine;

public static class TrainingLogger
{
    private static string LogDirectory =>
        Path.Combine(
            Directory.GetParent(Application.dataPath).FullName,
            "TrainingData",
            "Logs"
        );

    private static string LogPath =>
        Path.Combine(LogDirectory, "TrainingLog.csv");

    public static int GetLastEpisodeNumber()
    {
        if (!File.Exists(LogPath))
            return 0;

        try
        {
            string[] lines = File.ReadAllLines(LogPath);

            for (int i = lines.Length - 1; i >= 1; i--)
            {
                string[] values = lines[i].Split(',');

                if (values.Length > 0 &&
                    int.TryParse(values[0], out int episode))
                {
                    return episode;
                }
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning(exception.Message);
        }

        return 0;
    }
    public static void LogEpisode(
        int episode,
        float totalReward,
        float epsilon,
        int memoryCount)
    {
        try
        {
            Directory.CreateDirectory(LogDirectory);

            bool fileExists = File.Exists(LogPath);

            using (StreamWriter writer = new StreamWriter(
                LogPath, true, Encoding.UTF8))
            {
                if (!fileExists)
                {
                    writer.WriteLine(
                        "Episode,TotalReward,Epsilon,MemoryCount,DateTime"
                    );
                }

                string date = DateTime.Now.ToString(
                    "yyyy-MM-dd HH:mm:ss"
                );

                writer.WriteLine(
                    $"{episode},{totalReward:F4}," +
                    $"{epsilon:F4},{memoryCount},{date}"
                );
            }
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "Training log could not be saved: " +
                exception.Message
            );
        }
    }
}
