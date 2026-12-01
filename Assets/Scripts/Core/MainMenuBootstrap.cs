using UnityEngine;

public class MainMenuBootstrap : MonoBehaviour
{
    void Awake()
    {
        Time.timeScale = 1f;
        Application.runInBackground = true;
        UIFactory.InitFont();
        AudioManager.Init(gameObject);
        GameProgress.ApplyAudioVolume();
        BattleBootstrap.EnsureCamera();
        BattleBootstrap.EnsureEventSystem();
        gameObject.AddComponent<MainMenuUI>();
    }
}
