using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class LevelSaveData
{
    public int levelID;
    public bool finished;
    public bool lanternCollected;
    public bool moonCollected;
    public bool starCollected;
}

public static class SaveManager
{
    private const string PREFIX = "LEVEL_";

    // Kiểm tra Level đã hoàn thành chưa
    public static bool HasLevel(int levelID)
    {
        return PlayerPrefs.HasKey(GetKey(levelID));
    }

    // Lấy dữ liệu Level
    public static LevelSaveData GetLevel(int levelID)
    {
        string key = GetKey(levelID);

        if (!PlayerPrefs.HasKey(key))
            return null;

        string json = PlayerPrefs.GetString(key);

        return JsonUtility.FromJson<LevelSaveData>(json);
    }

    // Tạo hoặc cập nhật dữ liệu Level
    public static void SetLevel(LevelSaveData data)
    {
        string json = JsonUtility.ToJson(data);

        PlayerPrefs.SetString(GetKey(data.levelID), json);
        PlayerPrefs.Save();
    }

    private static string GetKey(int levelID)
    {
        return PREFIX + levelID;
    }

    public static void ResetAllLevels()
    {
        for (int i = 0; i < 10; i++)
        {
            PlayerPrefs.DeleteKey(GetKey(i));
        }

        PlayerPrefs.Save();
    }
}