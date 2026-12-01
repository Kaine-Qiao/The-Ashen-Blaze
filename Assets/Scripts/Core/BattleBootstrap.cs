using UnityEngine;
using UnityEngine.EventSystems;

public class BattleBootstrap : MonoBehaviour
{
    void Awake()
    {
        Time.timeScale = 1f;
        Application.runInBackground = true;
        Physics2D.gravity = Vector2.zero;
        Application.targetFrameRate = 60;

        UIFactory.InitFont();
        AudioManager.Init(gameObject);
        GameProgress.ApplyAudioVolume();
        EnsureCamera();
        EnsureEventSystem();

        var fxGo = new GameObject("FxManager");
        fxGo.AddComponent<FxManager>();

        var bm = gameObject.AddComponent<BattleManager>();
        var ai = gameObject.AddComponent<EnemyAI>();
        bm.Ai = ai;

        bm.Setup(GameProgress.SelectedLevel);

        var hudGo = new GameObject("BattleHUD");
        var hud = hudGo.AddComponent<BattleHUD>();
        bm.Hud = hud;
        hud.Build(bm);

        var rig = Camera.main.GetComponent<CameraRig>();
        if (rig != null && bm.PlayerBase != null)
            rig.FocusOn(bm.PlayerBase.transform.position);
    }

    public static void EnsureCamera()
    {
        if (Camera.main != null)
        {
            if (Camera.main.GetComponent<CameraRig>() == null && Camera.main.GetComponent<BattleHUD>() == null)
                Camera.main.gameObject.AddComponent<CameraRig>();
            if (Camera.main.GetComponent<AudioListener>() == null)
                Camera.main.gameObject.AddComponent<AudioListener>();
            return;
        }
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 4.6f;
        cam.backgroundColor = GameDB.Bg;
        cam.clearFlags = CameraClearFlags.SolidColor;
        go.transform.position = new Vector3(0f, -0.5f, -10f);
        go.AddComponent<CameraRig>();
        go.AddComponent<AudioListener>();
    }

    public static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        var go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<StandaloneInputModule>();
    }
}
