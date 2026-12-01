using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MainMenuUI : MonoBehaviour
{
    Canvas canvas;
    GameObject mainPanel;
    GameObject levelPanel;
    GameObject settingsPanel;
    Text volumeTxt;

    GameObject loadingOverlay;
    Image loadingFill;
    Text loadingPct;

    void Start()
    {
        UIFactory.InitFont();
        Build();
    }

    void Build()
    {
        var canvasGo = new GameObject("Canvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);
        canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        // 背景
        var bg = UIFactory.Img(canvas.transform, "bg", new Color(0.03f, 0.04f, 0.06f, 1f), ShapeFactory.Pixel);
        UIFactory.Fill(bg.rectTransform);

        var glow = UIFactory.Img(canvas.transform, "glow", new Color(GameDB.Accent.r, GameDB.Accent.g, GameDB.Accent.b, 0.10f), ShapeFactory.Glow);
        UIFactory.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, 80f, 1100f, 1100f);

        BuildMain();
        BuildLevels();
        BuildSettings();
        BuildLoading();

        var ver = UIFactory.Label(canvas.transform, "t", "v1.0  ·  The Ashen Blaze", 16, GameDB.TextDim, TextAnchor.LowerRight);
        UIFactory.Place(ver.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), -20f, 16f, 400f, 24f);

        ShowMain();
    }

    RectTransform Panel(Transform parent, string name, Vector2 anchor, Vector2 pivot,
        float x, float y, float w, float h, Color color, bool raycast = false)
    {
        var img = UIFactory.Img(parent, name, color, ShapeFactory.Square, raycast);
        UIFactory.Place(img.rectTransform, anchor, pivot, x, y, w, h);
        return img.rectTransform;
    }

    void BuildMain()
    {
        mainPanel = new GameObject("mainPanel", typeof(RectTransform));
        mainPanel.transform.SetParent(canvas.transform, false);
        UIFactory.Fill(mainPanel.GetComponent<RectTransform>());

        var title = UIFactory.Label(mainPanel.transform, "t", "THE ASHEN BLAZE", 86, GameDB.Accent, TextAnchor.MiddleCenter);
        UIFactory.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, 220f, 1200f, 110f);

        var sub = UIFactory.Label(mainPanel.transform, "t", "灰  烬  之  焰", 30, GameDB.TextDim, TextAnchor.MiddleCenter);
        UIFactory.Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, 150f, 800f, 50f);

        var start = UIFactory.Btn(mainPanel.transform, "start", "开始游戏", GameDB.Accent, Color.white, 26);
        UIFactory.Place(start.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, -20f, 360f, 62f);
        start.onClick.AddListener(() => { AudioManager.Play("click"); ShowLevels(); });

        var settings = UIFactory.Btn(mainPanel.transform, "settings", "设置", GameDB.Panel2, GameDB.TextMain, 24);
        UIFactory.Place(settings.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, -100f, 360f, 56f);
        settings.onClick.AddListener(() => { AudioManager.Play("click"); ShowSettings(); });

        var quit = UIFactory.Btn(mainPanel.transform, "quit", "退出游戏", GameDB.Panel2, GameDB.TextDim, 24);
        UIFactory.Place(quit.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, -172f, 360f, 56f);
        quit.onClick.AddListener(() =>
        {
            AudioManager.Play("click");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        });
    }

    void BuildLevels()
    {
        levelPanel = new GameObject("levelPanel", typeof(RectTransform));
        levelPanel.transform.SetParent(canvas.transform, false);
        UIFactory.Fill(levelPanel.GetComponent<RectTransform>());

        var title = UIFactory.Label(levelPanel.transform, "t", "选择关卡", 44, GameDB.TextMain, TextAnchor.MiddleCenter);
        UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0f, -80f, 800f, 70f);

        for (int i = 0; i < 3; i++)
        {
            int idx = i + 1;
            var lv = GameDB.Level(idx);
            bool unlocked = idx <= GameProgress.UnlockedLevel;

            var card = Panel(levelPanel.transform, "card" + idx, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                (i - 1) * 300f, 0f, 260f, 340f, unlocked ? GameDB.Panel2 : new Color(0.1f, 0.11f, 0.13f, 1f), true);

            var num = UIFactory.Label(card, "t", (idx).ToString(), 64, unlocked ? GameDB.Accent : GameDB.TextDim, TextAnchor.MiddleCenter);
            UIFactory.Place(num.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0f, -20f, 220f, 90f);

            var name = UIFactory.Label(card, "t", lv.Name, 26, unlocked ? GameDB.TextMain : GameDB.TextDim, TextAnchor.MiddleCenter);
            UIFactory.Place(name.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, 20f, 230f, 40f);

            var diff = UIFactory.Label(card, "t", "难度：" + lv.Difficulty, 20, unlocked ? GameDB.TextDim : GameDB.TextDim, TextAnchor.MiddleCenter);
            UIFactory.Place(diff.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, -24f, 230f, 30f);

            var stat = UIFactory.Label(card, "t", unlocked ? "点击进入" : "未解锁", 20, unlocked ? GameDB.Green : GameDB.Red, TextAnchor.MiddleCenter);
            UIFactory.Place(stat.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), 0f, 20f, 230f, 30f);

            var btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = card.GetComponent<Image>();
            btn.interactable = unlocked;
            var target = idx;
            btn.onClick.AddListener(() =>
            {
                AudioManager.Play("click");
                StartLoad(target);
            });
        }

        var back = UIFactory.Btn(levelPanel.transform, "back", "返回", GameDB.Panel2, GameDB.TextDim, 22);
        UIFactory.Place(back.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), 0f, 40f, 220f, 54f);
        back.onClick.AddListener(() => { AudioManager.Play("click"); ShowMain(); });
    }

    void BuildSettings()
    {
        settingsPanel = new GameObject("settingsPanel", typeof(RectTransform));
        settingsPanel.transform.SetParent(canvas.transform, false);
        UIFactory.Fill(settingsPanel.GetComponent<RectTransform>());

        var dim = UIFactory.Img(settingsPanel.transform, "dim", new Color(0f, 0f, 0f, 0.75f), ShapeFactory.Pixel, true);
        UIFactory.Fill(dim.rectTransform);

        var panel = Panel(settingsPanel.transform, "panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, 0f, 540f, 420f,
            new Color(GameDB.Panel.r, GameDB.Panel.g, GameDB.Panel.b, 0.99f), true);

        var title = UIFactory.Label(panel, "t", "设置", 32, GameDB.TextMain, TextAnchor.MiddleCenter);
        UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0f, -20f, 500f, 44f);

        var volLab = UIFactory.Label(panel, "t", "主音量", 22, GameDB.TextMain, TextAnchor.MiddleLeft);
        UIFactory.Place(volLab.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), 40f, -100f, 160f, 40f);

        var minus = UIFactory.Btn(panel, "minus", "－", GameDB.Panel2, GameDB.TextMain, 24);
        UIFactory.Place(minus.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), 230f, -100f, 56f, 40f);
        minus.onClick.AddListener(() => ChangeVolume(-0.1f));

        volumeTxt = UIFactory.Label(panel, "t", "70%", 22, GameDB.Accent, TextAnchor.MiddleCenter);
        UIFactory.Place(volumeTxt.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), 290f, -100f, 90f, 40f);

        var plus = UIFactory.Btn(panel, "plus", "＋", GameDB.Panel2, GameDB.TextMain, 24);
        UIFactory.Place(plus.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), 382f, -100f, 56f, 40f);
        plus.onClick.AddListener(() => ChangeVolume(0.1f));

        var fsBtn = UIFactory.Btn(panel, "fs", "切换全屏", GameDB.Panel2, GameDB.TextDim, 20);
        UIFactory.Place(fsBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), 40f, -170f, 240f, 44f);
        fsBtn.onClick.AddListener(() =>
        {
            bool fs = !Screen.fullScreen;
            Screen.fullScreen = fs;
            GameProgress.Fullscreen = fs;
            AudioManager.Play("click");
        });

        var reset = UIFactory.Btn(panel, "reset", "重置关卡进度", GameDB.Red * new Color(1f, 1f, 1f, 0.85f), Color.white, 20);
        UIFactory.Place(reset.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), 40f, -230f, 240f, 44f);
        reset.onClick.AddListener(() => { GameProgress.ResetProgress(); AudioManager.Play("click"); });

        var close = UIFactory.Btn(panel, "close", "关闭", GameDB.Accent, Color.white, 22);
        UIFactory.Place(close.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), 0f, 20f, 200f, 48f);
        close.onClick.AddListener(() => { AudioManager.Play("click"); ShowMain(); });

        UpdateVolumeText();
    }

    void ChangeVolume(float delta)
    {
        float v = Mathf.Clamp01(GameProgress.MasterVolume + delta);
        GameProgress.MasterVolume = v;
        AudioManager.SetMasterVolume(v);
        AudioManager.Play("click");
        UpdateVolumeText();
    }

    void UpdateVolumeText()
    {
        if (volumeTxt != null) volumeTxt.text = Mathf.RoundToInt(GameProgress.MasterVolume * 100f) + "%";
    }

    void BuildLoading()
    {
        var dim = UIFactory.Img(canvas.transform, "loading", new Color(0.03f, 0.04f, 0.06f, 1f), ShapeFactory.Pixel, true);
        UIFactory.Fill(dim.rectTransform);
        loadingOverlay = dim.gameObject;

        var title = UIFactory.Label(loadingOverlay.transform, "t", "加载中…", 30, GameDB.TextMain, TextAnchor.MiddleCenter);
        UIFactory.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, 42f, 400f, 40f);

        var barBg = UIFactory.Img(loadingOverlay.transform, "barbg", new Color(0.12f, 0.15f, 0.19f, 1f), ShapeFactory.Square);
        UIFactory.Place(barBg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, 0f, 480f, 16f);

        loadingFill = UIFactory.Img(barBg.transform, "fill", GameDB.Accent, ShapeFactory.Square);
        loadingFill.type = Image.Type.Filled;
        loadingFill.fillMethod = Image.FillMethod.Horizontal;
        loadingFill.fillOrigin = 0;
        loadingFill.fillAmount = 0f;
        UIFactory.Fill(loadingFill.rectTransform);

        loadingPct = UIFactory.Label(loadingOverlay.transform, "t", "0%", 18, GameDB.TextDim, TextAnchor.MiddleCenter);
        UIFactory.Place(loadingPct.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, -28f, 200f, 26f);

        loadingOverlay.SetActive(false);
    }

    void StartLoad(int level)
    {
        GameProgress.SelectedLevel = level;
        Time.timeScale = 1f;
        loadingOverlay.SetActive(true);
        loadingFill.fillAmount = 0f;
        loadingPct.text = "0%";
        StartCoroutine(LoadRoutine());
    }

    IEnumerator LoadRoutine()
    {
        yield return null;
        var op = SceneManager.LoadSceneAsync("Battle");
        if (op == null) yield break;
        op.allowSceneActivation = false;
        while (op.progress < 0.9f)
        {
            float p = Mathf.Clamp01(op.progress / 0.9f);
            loadingFill.fillAmount = p;
            loadingPct.text = Mathf.RoundToInt(p * 100f) + "%";
            yield return null;
        }
        loadingFill.fillAmount = 1f;
        loadingPct.text = "100%";
        yield return new WaitForSecondsRealtime(0.15f);
        op.allowSceneActivation = true;
    }

    void ShowMain()
    {
        mainPanel.SetActive(true);
        levelPanel.SetActive(false);
        settingsPanel.SetActive(false);
    }

    void ShowLevels()
    {
        mainPanel.SetActive(false);
        levelPanel.SetActive(true);
        settingsPanel.SetActive(false);
    }

    void ShowSettings()
    {
        mainPanel.SetActive(false);
        levelPanel.SetActive(false);
        settingsPanel.SetActive(true);
        UpdateVolumeText();
    }
}
