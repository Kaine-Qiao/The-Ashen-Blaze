using UnityEngine;

/// <summary>
/// 战役进度：只记「已通关到第几关」，线性解锁。
/// 通关即自动写 PlayerPrefs，关卡中途不做任何读档。
/// </summary>
public static class Progress
{
    const string KeyCleared = "blz_cleared";

    /// <summary>已通关的关卡数量（第 0..Cleared-1 关已通关）</summary>
    public static int Cleared { get; private set; }

    public static void Load()
    {
        Cleared = Mathf.Clamp(PlayerPrefs.GetInt(KeyCleared, 0), 0, LevelLibrary.Count);
    }

    public static void Save()
    {
        PlayerPrefs.SetInt(KeyCleared, Cleared);
        PlayerPrefs.Save();
    }

    public static bool IsUnlocked(int index) => index >= 0 && index <= Cleared && index < LevelLibrary.Count;

    public static bool IsCleared(int index) => index >= 0 && index < Cleared;

    /// <summary>通关第 index 关：解锁下一关。只在进度真的推进时写盘。</summary>
    public static void MarkCleared(int index)
    {
        int need = index + 1;
        if (need <= Cleared) return;
        Cleared = Mathf.Min(need, LevelLibrary.Count);
        Save();
    }

    /// <summary>清空进度（调试用，界面上没入口）</summary>
    public static void ResetAll()
    {
        Cleared = 0;
        Save();
    }
}
