using UnityEngine;

public static class GameProgress
{
    const string KeyUnlocked = "TAB_UnlockedLevel";
    const string KeySelected = "TAB_SelectedLevel";
    const string KeyMaster = "TAB_MasterVolume";
    const string KeyFullscreen = "TAB_Fullscreen";

    public static int UnlockedLevel
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt(KeyUnlocked, 1), 1, 3); }
    }

    public static int SelectedLevel
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt(KeySelected, 1), 1, 3); }
        set { PlayerPrefs.SetInt(KeySelected, Mathf.Clamp(value, 1, 3)); PlayerPrefs.Save(); }
    }

    public static void CompleteLevel(int level)
    {
        int unlocked = Mathf.Max(UnlockedLevel, Mathf.Min(3, level + 1));
        PlayerPrefs.SetInt(KeyUnlocked, unlocked);
        PlayerPrefs.Save();
    }

    public static float MasterVolume
    {
        get { return PlayerPrefs.GetFloat(KeyMaster, 0.7f); }
        set { PlayerPrefs.SetFloat(KeyMaster, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    public static bool Fullscreen
    {
        get { return PlayerPrefs.GetInt(KeyFullscreen, 1) == 1; }
        set { PlayerPrefs.SetInt(KeyFullscreen, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static void ResetProgress()
    {
        PlayerPrefs.DeleteKey(KeyUnlocked);
        PlayerPrefs.DeleteKey(KeySelected);
        PlayerPrefs.Save();
    }

    public static void ApplyAudioVolume()
    {
        AudioManager.SetMasterVolume(MasterVolume);
    }
}
