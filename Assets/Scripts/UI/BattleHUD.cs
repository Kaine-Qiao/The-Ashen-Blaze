using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class BattleHUD : MonoBehaviour
{
    class Entry
    {
        public BuildingDef def;
        public int cat;
        public int idx;
        public GameObject go;
        public Image bg;
        public Text name;
        public Text cost;
        public Text lockText;
        public Button btn;
    }

    class ToastItem
    {
        public string msg;
        public float until;
    }

    class TechRow
    {
        public TechId id;
        public Button btn;
        public Text state;
    }

    BattleManager bm;
    Canvas canvas;

    Text goldTxt, oreTxt, woodTxt, foodTxt;
    Text levelTxt, timeTxt, speedTxt;
    Text alertText;
    Text pauseLbl;

    Image[] warningStrips;

    RectTransform buildBar;
    readonly List<Entry> entries = new List<Entry>();
    readonly List<GameObject> tabObjs = new List<GameObject>();
    readonly List<Text> tabTexts = new List<Text>();
    readonly List<Image> tabImgs = new List<Image>();
    int catIndex;

    GameObject selPanel;
    Text selTitle, selInfo;
    Button upgBtn, sellBtn;
    Text upgLbl, sellLbl;
    Button techBtn;
    Text techBtnLbl;

    GameObject techOverlay;
    readonly List<TechRow> techRows = new List<TechRow>();

    GameObject pauseOverlay, resultOverlay, helpOverlay, settingsOverlay;
    Text resultTitle, resultStats;
    Text volumeTxt;

    RectTransform mapInner;
    readonly List<Image> dots = new List<Image>();
    Image camView;

    Text toastText;
    readonly List<ToastItem> toasts = new List<ToastItem>();

    GameObject tooltip;
    Text tooltipText;

    float refreshTimer;
    float mapTimer;
    float buildRefreshTimer;
    float techHintTimer;
    bool techHintShown;
    bool mapVisible = true;

    static readonly string[][] CatDefIds =
    {
        new[] { "ore", "wood", "food" },
        new[] { "inf", "arc", "shd", "cav", "asm" },
        new[] { "arrow", "cannon" },
        new[] { "array" }
    };
    static readonly string[] CatNames = { "资源", "兵种", "防御", "文化" };

    // ============================================================
    public void Build(BattleManager manager)
    {
        bm = manager;

        var canvasGo = new GameObject("Canvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);
        canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        BuildWarning();
        BuildResourceBar();
        BuildTopCenter();
        BuildTopRight();
        BuildBuildBar();
        BuildSelectionPanel();
        BuildTechOverlay();
        BuildPauseOverlay();
        BuildResultOverlay();
        BuildHelpOverlay();
        BuildSettingsOverlay();
        BuildMinimap();
        BuildToasts();
        BuildTooltip();

        SelectCategory(0);
        RefreshAll();
    }

    // ============================================================
    // 构建 UI 辅助
    RectTransform Panel(Transform parent, string name, Vector2 anchor, Vector2 pivot,
        float x, float y, float w, float h, Color color, bool raycast = false)
    {
        var img = UIFactory.Img(parent, name, color, ShapeFactory.Square, raycast);
        UIFactory.Place(img.rectTransform, anchor, pivot, x, y, w, h);
        return img.rectTransform;
    }

    Text Label(Transform parent, string content, int size, Color color, TextAnchor anchor)
    {
        var t = UIFactory.Label(parent, "t", content, size, color, anchor);
        return t;
    }

    void BuildWarning()
    {
        warningStrips = new Image[4];
        Vector2 lm = new Vector2(0.5f, 0.5f);
        warningStrips[0] = UIFactory.Img(canvas.transform, "warnTop", new Color(1f, 0.15f, 0.15f, 0f), ShapeFactory.Pixel);
        UIFactory.Place(warningStrips[0].rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0f, 0f, 0f, 14f);
        warningStrips[0].rectTransform.anchorMin = new Vector2(0f, 1f);
        warningStrips[0].rectTransform.anchorMax = new Vector2(1f, 1f);
        warningStrips[0].rectTransform.offsetMin = new Vector2(0f, -14f);
        warningStrips[0].rectTransform.offsetMax = Vector2.zero;

        warningStrips[1] = UIFactory.Img(canvas.transform, "warnBottom", new Color(1f, 0.15f, 0.15f, 0f), ShapeFactory.Pixel);
        warningStrips[1].rectTransform.anchorMin = new Vector2(0f, 0f);
        warningStrips[1].rectTransform.anchorMax = new Vector2(1f, 0f);
        warningStrips[1].rectTransform.offsetMin = Vector2.zero;
        warningStrips[1].rectTransform.offsetMax = new Vector2(0f, 14f);

        warningStrips[2] = UIFactory.Img(canvas.transform, "warnLeft", new Color(1f, 0.15f, 0.15f, 0f), ShapeFactory.Pixel);
        warningStrips[2].rectTransform.anchorMin = new Vector2(0f, 0f);
        warningStrips[2].rectTransform.anchorMax = new Vector2(0f, 1f);
        warningStrips[2].rectTransform.offsetMin = Vector2.zero;
        warningStrips[2].rectTransform.offsetMax = new Vector2(14f, 0f);

        warningStrips[3] = UIFactory.Img(canvas.transform, "warnRight", new Color(1f, 0.15f, 0.15f, 0f), ShapeFactory.Pixel);
        warningStrips[3].rectTransform.anchorMin = new Vector2(1f, 0f);
        warningStrips[3].rectTransform.anchorMax = new Vector2(1f, 1f);
        warningStrips[3].rectTransform.offsetMin = new Vector2(-14f, 0f);
        warningStrips[3].rectTransform.offsetMax = Vector2.zero;
    }

    void BuildResourceBar()
    {
        var bar = Panel(canvas.transform, "resbar", new Vector2(0f, 1f), new Vector2(0f, 1f), 16f, -16f, 452f, 62f,
            new Color(GameDB.Panel.r, GameDB.Panel.g, GameDB.Panel.b, 0.92f));

        var g = AddResCell(bar, 8f, GameDB.ColGold, "金");
        goldTxt = g;
        var o = AddResCell(bar, 118f, GameDB.ColOre, "矿");
        oreTxt = o;
        var w = AddResCell(bar, 228f, GameDB.ColWood, "木");
        woodTxt = w;
        var f = AddResCell(bar, 338f, GameDB.ColFood, "粮");
        foodTxt = f;
    }

    Text AddResCell(RectTransform parent, float x, Color color, string label)
    {
        var icon = UIFactory.Img(parent, "icon", color, ShapeFactory.Diamond);
        UIFactory.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), x, 0f, 22f, 22f);
        var lab = Label(parent, label, 18, GameDB.TextDim, TextAnchor.MiddleLeft);
        UIFactory.Place(lab.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), x + 28f, 11f, 30f, 26f);
        var val = Label(parent, "0", 26, color, TextAnchor.MiddleLeft);
        UIFactory.Place(val.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), x + 58f, -2f, 60f, 32f);
        return val;
    }

    void BuildTopCenter()
    {
        var panel = Panel(canvas.transform, "topcenter", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0f, -16f, 360f, 62f,
            new Color(GameDB.Panel.r, GameDB.Panel.g, GameDB.Panel.b, 0.92f));
        levelTxt = Label(panel, "", 24, GameDB.TextMain, TextAnchor.MiddleCenter);
        UIFactory.Place(levelTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0f, -6f, 340f, 30f);
        timeTxt = Label(panel, "", 20, GameDB.TextDim, TextAnchor.MiddleCenter);
        UIFactory.Place(timeTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), 0f, 6f, 340f, 26f);

        alertText = Label(canvas.transform, "基地正在被攻击！", 24, GameDB.Red, TextAnchor.MiddleCenter);
        UIFactory.Place(alertText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0f, -86f, 600f, 34f);
        alertText.gameObject.SetActive(false);
    }

    void BuildTopRight()
    {
        var pauseBtn = UIFactory.Btn(canvas.transform, "pause", "暂停", GameDB.Panel2, GameDB.TextMain, 22);
        UIFactory.Place(pauseBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), -16f, -16f, 100f, 46f);
        pauseLbl = pauseBtn.GetComponentInChildren<Text>();
        pauseBtn.onClick.AddListener(() =>
        {
            AudioManager.Play("click");
            if (bm.Over) return;
            bm.TogglePause();
        });

        var speedBtn = UIFactory.Btn(canvas.transform, "speed", "1x", GameDB.Panel2, GameDB.Accent, 22);
        UIFactory.Place(speedBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), -124f, -16f, 90f, 46f);
        speedTxt = speedBtn.GetComponentInChildren<Text>();
        speedBtn.onClick.AddListener(() =>
        {
            AudioManager.Play("click");
            bm.ToggleSpeed();
        });
    }

    void BuildBuildBar()
    {
        buildBar = Panel(canvas.transform, "buildbar", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), 0f, 12f, 940f, 168f,
            new Color(GameDB.Panel.r, GameDB.Panel.g, GameDB.Panel.b, 0.94f));

        // 分类标签
        for (int i = 0; i < CatNames.Length; i++)
        {
            int idx = i;
            var tab = UIFactory.Btn(buildBar, "tab" + i, CatNames[i], GameDB.Panel2, GameDB.TextDim, 20);
            UIFactory.Place(tab.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), 12f + i * 108f, -10f, 100f, 38f);
            var timg = tab.GetComponent<Image>();
            var ttext = tab.GetComponentInChildren<Text>();
            tab.onClick.AddListener(() => { AudioManager.Play("click"); SelectCategory(idx); });
            tabObjs.Add(tab.gameObject);
            tabImgs.Add(timg);
            tabTexts.Add(ttext);
        }

        // 塔按钮
        for (int c = 0; c < CatDefIds.Length; c++)
        {
            for (int i = 0; i < CatDefIds[c].Length; i++)
            {
                var def = GameDB.Build(CatDefIds[c][i]);
                entries.Add(CreateEntry(def, c, i));
            }
        }
    }

    Entry CreateEntry(BuildingDef def, int cat, int idx)
    {
        var e = new Entry { def = def, cat = cat, idx = idx };
        var go = new GameObject("entry_" + def.Id, typeof(RectTransform));
        go.transform.SetParent(buildBar, false);
        e.go = go;
        e.bg = go.AddComponent<Image>();
        e.bg.sprite = ShapeFactory.Square;
        e.bg.color = GameDB.Panel2;
        e.btn = go.AddComponent<Button>();
        e.btn.targetGraphic = e.bg;
        var cb = e.btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
        e.btn.colors = cb;

        var glyph = UIFactory.Img(go.transform, "g", def.Tint, GameDB.ShapeSprite(def.Sprite));
        UIFactory.Place(glyph.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0f, -7f, 26f, 26f);

        e.name = Label(go.transform, def.Name, 17, GameDB.TextMain, TextAnchor.MiddleCenter);
        UIFactory.Place(e.name.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, 6f, 96f, 22f);

        e.cost = Label(go.transform, def.BuildCost.Text, 13, GameDB.TextDim, TextAnchor.UpperCenter);
        UIFactory.Place(e.cost.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), 0f, 6f, 94f, 36f);

        e.lockText = Label(go.transform, "", 15, GameDB.TextDim, TextAnchor.MiddleCenter);
        UIFactory.Place(e.lockText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), 0f, 8f, 96f, 22f);

        e.btn.onClick.AddListener(() =>
        {
            AudioManager.Play("click");
            bm.BeginPlace(def);
        });
        return e;
    }

    void LayoutCategory(int cat)
    {
        int total = CatDefIds[cat].Length;
        float totalW = total * 104f - 8f;
        float startX = (940f - totalW) * 0.5f;
        foreach (var e in entries)
        {
            bool show = e.cat == cat;
            e.go.SetActive(show);
            if (show)
            {
                UIFactory.Place(e.go.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    startX + e.idx * 104f, -56f, 96f, 100f);
            }
        }
    }

    void SelectCategory(int cat)
    {
        catIndex = cat;
        for (int i = 0; i < tabObjs.Count; i++)
        {
            bool on = i == cat;
            tabImgs[i].color = on ? GameDB.Accent : GameDB.Panel2;
            tabTexts[i].color = on ? Color.white : GameDB.TextDim;
        }
        LayoutCategory(cat);
        RefreshBuildButtons();
    }

    void BuildSelectionPanel()
    {
        selPanel = Panel(canvas.transform, "selpanel", new Vector2(0f, 0f), new Vector2(0f, 0f), 16f, 16f, 372f, 262f,
            new Color(GameDB.Panel.r, GameDB.Panel.g, GameDB.Panel.b, 0.96f), true).gameObject;

        selTitle = Label(selPanel.transform, "", 24, GameDB.TextMain, TextAnchor.MiddleLeft);
        UIFactory.Place(selTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), 16f, -10f, 340f, 34f);

        selInfo = Label(selPanel.transform, "", 18, GameDB.TextDim, TextAnchor.UpperLeft);
        UIFactory.Place(selInfo.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), 16f, -50f, 340f, 128f);

        upgBtn = UIFactory.Btn(selPanel.transform, "upg", "升级", GameDB.Green * new Color(1f, 1f, 1f, 0.85f), Color.black, 20);
        UIFactory.Place(upgBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), 16f, 16f, 165f, 48f);
        upgLbl = upgBtn.GetComponentInChildren<Text>();
        upgBtn.onClick.AddListener(() => { AudioManager.Play("click"); bm.UpgradeSelected(); RefreshSelection(); });

        sellBtn = UIFactory.Btn(selPanel.transform, "sell", "拆除", GameDB.Red * new Color(1f, 1f, 1f, 0.85f), Color.white, 20);
        UIFactory.Place(sellBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), 191f, 16f, 165f, 48f);
        sellLbl = sellBtn.GetComponentInChildren<Text>();
        sellBtn.onClick.AddListener(() => { AudioManager.Play("click"); bm.SellSelected(); });

        techBtn = UIFactory.Btn(selPanel.transform, "tech", "科技研究", GameDB.Accent, Color.white, 20);
        UIFactory.Place(techBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), 16f, 72f, 340f, 44f);
        techBtnLbl = techBtn.GetComponentInChildren<Text>();
        techBtn.onClick.AddListener(() => { AudioManager.Play("click"); ToggleTech(); });

        selPanel.SetActive(false);
    }

    void BuildTechOverlay()
    {
        techOverlay = FullOverlay("techOverlay", out var dim);
        var panel = Panel(dim.transform, "panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, 0f, 760f, 520f,
            new Color(GameDB.Panel.r, GameDB.Panel.g, GameDB.Panel.b, 0.99f), true);

        var title = Label(panel, "科技研究", 30, GameDB.TextMain, TextAnchor.MiddleCenter);
        UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0f, -16f, 700f, 40f);

        for (int i = 0; i < GameDB.Techs.Length; i++)
        {
            var tech = GameDB.Techs[i];
            float y = -70f - i * 78f;
            var row = Panel(panel, "row" + i, new Vector2(0f, 1f), new Vector2(0f, 1f), 24f, y, 712f, 68f, GameDB.Panel2);

            var nm = Label(row, tech.Name, 23, GameDB.TextMain, TextAnchor.MiddleLeft);
            UIFactory.Place(nm.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), 16f, 10f, 150f, 30f);

            var ds = Label(row, tech.Desc + "    " + tech.Cost.Text, 16, GameDB.TextDim, TextAnchor.MiddleLeft);
            UIFactory.Place(ds.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), 16f, -14f, 460f, 24f);

            var btn = UIFactory.Btn(row, "research", "研究", GameDB.Accent, Color.white, 20);
            UIFactory.Place(btn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), -14f, 0f, 120f, 46f);
            var stateTxt = btn.GetComponentInChildren<Text>();
            var id = tech.Id;
            btn.onClick.AddListener(() =>
            {
                if (bm.Research(Faction.Player, id)) { AudioManager.Play("click"); RefreshTech(); }
                else AudioManager.Play("error", 0.4f);
            });

            techRows.Add(new TechRow { id = id, btn = btn, state = stateTxt });
        }

        var close = UIFactory.Btn(panel, "close", "关闭", GameDB.Panel2, GameDB.TextDim, 20);
        UIFactory.Place(close.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), 0f, 16f, 160f, 44f);
        close.onClick.AddListener(() => { AudioManager.Play("click"); ToggleTech(); });

        techOverlay.SetActive(false);
    }

    void BuildPauseOverlay()
    {
        pauseOverlay = FullOverlay("pauseOverlay", out var dim);
        var panel = Panel(dim.transform, "panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, 0f, 420f, 460f,
            new Color(GameDB.Panel.r, GameDB.Panel.g, GameDB.Panel.b, 0.99f), true);

        var title = Label(panel, "暂停", 34, GameDB.TextMain, TextAnchor.MiddleCenter);
        UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0f, -24f, 380f, 44f);

        var cont = UIFactory.Btn(panel, "continue", "继续游戏", GameDB.Accent, Color.white, 22);
        UIFactory.Place(cont.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0f, -90f, 320f, 54f);
        cont.onClick.AddListener(() => { AudioManager.Play("click"); bm.SetPaused(false); });

        var restart = UIFactory.Btn(panel, "restart", "重开本关", GameDB.Panel2, GameDB.TextMain, 22);
        UIFactory.Place(restart.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0f, -156f, 320f, 54f);
        restart.onClick.AddListener(() => { AudioManager.Play("click"); bm.RestartLevel(); });

        var settings = UIFactory.Btn(panel, "settings", "设置", GameDB.Panel2, GameDB.TextMain, 22);
        UIFactory.Place(settings.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0f, -222f, 320f, 54f);
        settings.onClick.AddListener(() => { AudioManager.Play("click"); settingsOverlay.SetActive(true); });

        var menu = UIFactory.Btn(panel, "menu", "返回主菜单", GameDB.Panel2, GameDB.TextDim, 22);
        UIFactory.Place(menu.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0f, -288f, 320f, 54f);
        menu.onClick.AddListener(() => { AudioManager.Play("click"); bm.BackToMenu(); });

        var hint = Label(panel, "按 ESC 继续", 17, GameDB.TextDim, TextAnchor.MiddleCenter);
        UIFactory.Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), 0f, 16f, 380f, 26f);

        pauseOverlay.SetActive(false);
    }

    void BuildResultOverlay()
    {
        resultOverlay = FullOverlay("resultOverlay", out var dim);
        var panel = Panel(dim.transform, "panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, 0f, 560f, 560f,
            new Color(GameDB.Panel.r, GameDB.Panel.g, GameDB.Panel.b, 0.99f), true);

        resultTitle = Label(panel, "胜 利", 54, GameDB.Accent, TextAnchor.MiddleCenter);
        UIFactory.Place(resultTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0f, -26f, 520f, 70f);

        resultStats = Label(panel, "", 20, GameDB.TextDim, TextAnchor.UpperCenter);
        UIFactory.Place(resultStats.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0f, -104f, 500f, 230f);

        var restart = UIFactory.Btn(panel, "restart", "重开本关", GameDB.Panel2, GameDB.TextMain, 22);
        UIFactory.Place(restart.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), 0f, 150f, 460f, 54f);
        restart.onClick.AddListener(() => { AudioManager.Play("click"); bm.RestartLevel(); });

        var next = UIFactory.Btn(panel, "next", "下一关", GameDB.Accent, Color.white, 22);
        UIFactory.Place(next.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), 0f, 86f, 460f, 54f);
        next.onClick.AddListener(() => { AudioManager.Play("click"); bm.NextLevel(); });
        next.gameObject.name = "nextBtn";

        var menu = UIFactory.Btn(panel, "menu", "返回关卡选择", GameDB.Panel2, GameDB.TextDim, 22);
        UIFactory.Place(menu.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), 0f, 22f, 460f, 54f);
        menu.onClick.AddListener(() => { AudioManager.Play("click"); bm.BackToMenu(); });

        resultOverlay.SetActive(false);
    }

    void BuildHelpOverlay()
    {
        helpOverlay = FullOverlay("helpOverlay", out var dim);
        var panel = Panel(dim.transform, "panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, 0f, 640f, 560f,
            new Color(GameDB.Panel.r, GameDB.Panel.g, GameDB.Panel.b, 0.99f), true);

        var title = Label(panel, "快捷键说明", 30, GameDB.TextMain, TextAnchor.MiddleCenter);
        UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0f, -18f, 600f, 40f);

        string help =
            "1~9        快速选择对应塔\n" +
            "左键       放置建筑 / 选中目标\n" +
            "右键       取消建造 / 关闭面板\n" +
            "ESC        退出建造 / 暂停\n" +
            "空格       镜头回到自己基地\n" +
            "WASD/方向键 平移镜头\n" +
            "滚轮       缩放镜头\n" +
            "P          暂停 / 继续\n" +
            "Tab        切换 1x / 2x 倍速\n" +
            "M          显示 / 隐藏小地图\n" +
            "H          打开 / 关闭本说明";

        var body = Label(panel, help, 20, GameDB.TextDim, TextAnchor.UpperLeft);
        UIFactory.Place(body.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), 44f, -74f, 560f, 420f);

        var close = UIFactory.Btn(panel, "close", "关闭", GameDB.Panel2, GameDB.TextDim, 20);
        UIFactory.Place(close.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), 0f, 16f, 160f, 44f);
        close.onClick.AddListener(() => { AudioManager.Play("click"); helpOverlay.SetActive(false); });

        helpOverlay.SetActive(false);
    }

    void BuildSettingsOverlay()
    {
        settingsOverlay = FullOverlay("settingsOverlay", out var dim);
        var panel = Panel(dim.transform, "panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, 0f, 520f, 380f,
            new Color(GameDB.Panel.r, GameDB.Panel.g, GameDB.Panel.b, 0.99f), true);

        var title = Label(panel, "设置", 30, GameDB.TextMain, TextAnchor.MiddleCenter);
        UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0f, -18f, 480f, 40f);

        var volLab = Label(panel, "主音量", 22, GameDB.TextMain, TextAnchor.MiddleLeft);
        UIFactory.Place(volLab.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), 40f, -90f, 160f, 40f);

        var minus = UIFactory.Btn(panel, "minus", "－", GameDB.Panel2, GameDB.TextMain, 24);
        UIFactory.Place(minus.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), 220f, -90f, 56f, 40f);
        minus.onClick.AddListener(() => { ChangeVolume(-0.1f); });

        volumeTxt = Label(panel, "70%", 22, GameDB.Accent, TextAnchor.MiddleCenter);
        UIFactory.Place(volumeTxt.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), 280f, -90f, 90f, 40f);

        var plus = UIFactory.Btn(panel, "plus", "＋", GameDB.Panel2, GameDB.TextMain, 24);
        UIFactory.Place(plus.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), 372f, -90f, 56f, 40f);
        plus.onClick.AddListener(() => { ChangeVolume(0.1f); });

        var fsLab = Label(panel, "全屏", 22, GameDB.TextMain, TextAnchor.MiddleLeft);
        UIFactory.Place(fsLab.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), 40f, -156f, 160f, 40f);

        var fsBtn = UIFactory.Btn(panel, "fs", "切换", GameDB.Panel2, GameDB.TextDim, 20);
        UIFactory.Place(fsBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), 220f, -156f, 208f, 40f);
        fsBtn.onClick.AddListener(() =>
        {
            bool fs = !Screen.fullScreen;
            Screen.fullScreen = fs;
            GameProgress.Fullscreen = fs;
            AudioManager.Play("click");
        });

        var close = UIFactory.Btn(panel, "close", "关闭", GameDB.Accent, Color.white, 22);
        UIFactory.Place(close.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), 0f, 20f, 200f, 48f);
        close.onClick.AddListener(() => { AudioManager.Play("click"); settingsOverlay.SetActive(false); });

        settingsOverlay.SetActive(false);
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

    void BuildMinimap()
    {
        var panel = Panel(canvas.transform, "minimap", new Vector2(1f, 0f), new Vector2(1f, 0f), -16f, 16f, 252f, 104f,
            new Color(GameDB.Panel.r, GameDB.Panel.g, GameDB.Panel.b, 0.94f), true);

        var title = Label(panel, "小地图 (M)", 15, GameDB.TextDim, TextAnchor.MiddleLeft);
        UIFactory.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), 10f, -4f, 200f, 22f);

        var innerBg = UIFactory.Img(panel, "mapbg", new Color(0.04f, 0.06f, 0.09f, 1f), ShapeFactory.Square, true);
        UIFactory.Place(innerBg.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), 11f, 10f, 230f, 62f);
        mapInner = innerBg.rectTransform;

        // 点击跳转
        var jump = innerBg.gameObject.AddComponent<Button>();
        jump.targetGraphic = innerBg;
        jump.onClick.AddListener(OnMinimapClick);

        camView = UIFactory.Img(mapInner, "cam", new Color(1f, 1f, 1f, 0.75f), ShapeFactory.Frame);
        camView.rectTransform.anchorMin = new Vector2(0f, 0f);
        camView.rectTransform.anchorMax = new Vector2(0f, 0f);
        camView.rectTransform.pivot = new Vector2(0f, 0f);

        for (int i = 0; i < 260; i++)
        {
            var d = UIFactory.Img(mapInner, "d" + i, Color.white, ShapeFactory.Pixel);
            d.rectTransform.anchorMin = new Vector2(0f, 0f);
            d.rectTransform.anchorMax = new Vector2(0f, 0f);
            d.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            d.gameObject.SetActive(false);
            dots.Add(d);
        }
    }

    void OnMinimapClick()
    {
        Vector2 local;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(mapInner, Input.mousePosition, null, out local))
        {
            float w = mapInner.rect.width, h = mapInner.rect.height;
            float nx = Mathf.Clamp01(local.x / w);
            float ny = Mathf.Clamp01(local.y / h);
            float worldX = Mathf.Lerp(GameDB.WorldMinX, GameDB.WorldMaxX, nx);
            float worldY = Mathf.Lerp(GameDB.WorldMinY, GameDB.WorldMaxY, ny);
            var rig = Camera.main != null ? Camera.main.GetComponent<CameraRig>() : null;
            if (rig != null) rig.FocusOn(new Vector3(worldX, worldY, 0f));
        }
    }

    void BuildToasts()
    {
        toastText = Label(canvas.transform, "", 22, GameDB.TextMain, TextAnchor.UpperCenter);
        UIFactory.Place(toastText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0f, -92f, 700f, 120f);
    }

    void BuildTooltip()
    {
        var rt = Panel(canvas.transform, "tooltip", new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), 0f, 0f, 310f, 158f,
            new Color(GameDB.Panel2.r, GameDB.Panel2.g, GameDB.Panel2.b, 0.98f), false);
        tooltipText = Label(rt, "", 17, GameDB.TextMain, TextAnchor.UpperLeft);
        UIFactory.Stretch(tooltipText.rectTransform, 14f, 10f, 14f, 10f);
        tooltip = rt.gameObject;
        tooltip.SetActive(false);
    }

    GameObject FullOverlay(string name, out Image dim)
    {
        dim = UIFactory.Img(canvas.transform, name, new Color(0f, 0f, 0f, 0.72f), ShapeFactory.Pixel, true);
        UIFactory.Fill(dim.rectTransform);
        return dim.gameObject;
    }

    // ============================================================
    void Update()
    {
        if (bm == null) return;

        UpdateHotkeys();

        refreshTimer += Time.unscaledDeltaTime;
        if (refreshTimer >= 0.12f)
        {
            refreshTimer = 0f;
            UpdateResourceTexts();
            UpdateTimerText();
            UpdateWarning();
            RefreshSelection();
        }

        buildRefreshTimer += Time.unscaledDeltaTime;
        if (buildRefreshTimer >= 0.3f)
        {
            buildRefreshTimer = 0f;
            RefreshBuildButtons();
        }

        mapTimer += Time.unscaledDeltaTime;
        if (mapTimer >= 0.2f)
        {
            mapTimer = 0f;
            if (mapVisible) RefreshMinimap();
        }

        techHintTimer += Time.unscaledDeltaTime;
        if (techHintTimer >= 1f)
        {
            techHintTimer = 0f;
            if (!techHintShown && !bm.Over)
            {
                string reason;
                for (int i = 0; i < GameDB.Techs.Length; i++)
                {
                    if (bm.CanResearch(Faction.Player, GameDB.Techs[i], out reason))
                    {
                        techHintShown = true;
                        Toast("科技可研究：点击我方大本营");
                        break;
                    }
                }
            }
        }

        UpdateToasts();
        UpdateButtons();
        UpdateTooltip();
    }

    void UpdateTooltip()
    {
        if (bm == null) return;
        bool overlay = techOverlay.activeSelf || pauseOverlay.activeSelf || resultOverlay.activeSelf
            || helpOverlay.activeSelf || settingsOverlay.activeSelf;

        if (overlay || bm.Paused || bm.Over || bm.PlaceDef != null)
        {
            if (tooltip.activeSelf) tooltip.SetActive(false);
            return;
        }

        Vector2 mp = Input.mousePosition;
        Entry hover = null;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (!e.go.activeSelf) continue;
            var rt = e.go.GetComponent<RectTransform>();
            if (RectTransformUtility.RectangleContainsScreenPoint(rt, mp, null)) { hover = e; break; }
        }

        if (hover == null)
        {
            if (tooltip.activeSelf) tooltip.SetActive(false);
            return;
        }

        tooltip.SetActive(true);
        tooltipText.text = Describe(hover.def);

        Vector2 local;
        var canvasRt = canvas.GetComponent<RectTransform>();
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, mp, null, out local);
        float halfW = canvasRt.rect.width * 0.5f;
        float halfH = canvasRt.rect.height * 0.5f;
        float x = Mathf.Clamp(local.x + 18f, -halfW + 16f, halfW - 326f);
        float y = Mathf.Clamp(local.y, -halfH + 16f, halfH - 174f);
        tooltip.GetComponent<RectTransform>().anchoredPosition = new Vector2(x, y);
    }

    string Describe(BuildingDef d)
    {
        string s = "<color=#FFD166>" + d.Name + "</color>   " + d.SizeX + "×" + d.SizeY + " 格   血量 " + d.Hp + "\n";
        s += "造价：<color=#9AA7B8>" + d.BuildCost.Text + "</color>\n";
        if (d.NeedsTech) s += "<color=#FF6B3D>需要研究「" + GameDB.Tech(d.RequiredTech).Name + "」</color>\n";
        if (d.Category == TowerCategory.Resource)
        {
            string y = "";
            for (int i = 0; i < 4; i++)
            {
                if (d.Yield[i] <= 0) continue;
                y += (i == 0 ? d.Yield[i] + "金 " : i == 1 ? d.Yield[i] + "矿 " : i == 2 ? d.Yield[i] + "木 " : d.Yield[i] + "粮 ");
            }
            s += "产出：" + y + "\n间隔：" + d.YieldInterval.ToString("0.0") + " 秒";
        }
        else if (d.Category == TowerCategory.Barracks)
        {
            s += "兵种：" + GameDB.Unit(d.Unit).Name + "   每 " + d.SpawnInterval.ToString("0.0") + " 秒出 " + d.SpawnCount + " 个";
        }
        else if (d.Category == TowerCategory.Defense)
        {
            s += "伤害：" + d.Damage.ToString("0") + "   范围：" + d.Range.ToString("0.0") + "\n间隔：" + d.AttackInterval.ToString("0.0") + " 秒";
            if (d.IsCannon) s += "   溅射半径 " + d.SplashRadius.ToString("0.0");
        }
        else if (d.Category == TowerCategory.Culture)
        {
            s += "伤害：" + d.Damage.ToString("0") + "   范围：" + d.Range.ToString("0.0") + "\n间隔：" + d.AttackInterval.ToString("0.0") + " 秒   最多 " + d.MaxTargets + " 目标";
        }
        return s;
    }

    void UpdateHotkeys()
    {
        bool overlay = techOverlay.activeSelf || pauseOverlay.activeSelf || resultOverlay.activeSelf
            || helpOverlay.activeSelf || settingsOverlay.activeSelf;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (settingsOverlay.activeSelf) { settingsOverlay.SetActive(false); return; }
            if (helpOverlay.activeSelf) { helpOverlay.SetActive(false); return; }
            if (techOverlay.activeSelf) { techOverlay.SetActive(false); return; }
            if (pauseOverlay.activeSelf) { bm.SetPaused(false); return; }
            if (bm.PlaceDef != null) { bm.CancelPlace(); return; }
            if (bm.Over) return;
            bm.TogglePause();
            return;
        }

        if (overlay || bm.Over) return;

        if (Input.GetKeyDown(KeyCode.P)) bm.TogglePause();
        if (Input.GetKeyDown(KeyCode.Tab)) bm.ToggleSpeed();
        if (Input.GetKeyDown(KeyCode.H)) helpOverlay.SetActive(true);
        if (Input.GetKeyDown(KeyCode.M))
        {
            mapVisible = !mapVisible;
            mapInner.parent.gameObject.SetActive(mapVisible);
        }

        for (int i = 0; i < 9; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
            {
                var flat = FlatDefs();
                if (i < flat.Count) bm.BeginPlace(flat[i]);
            }
        }
    }

    List<BuildingDef> FlatDefs()
    {
        var list = new List<BuildingDef>();
        for (int c = 0; c < CatDefIds.Length; c++)
            for (int i = 0; i < CatDefIds[c].Length; i++)
                list.Add(GameDB.Build(CatDefIds[c][i]));
        return list;
    }

    void UpdateResourceTexts()
    {
        goldTxt.text = bm.Player.Gold.ToString();
        oreTxt.text = bm.Player.Ore.ToString();
        woodTxt.text = bm.Player.Wood.ToString();
        foodTxt.text = bm.Player.Food.ToString();
        levelTxt.text = "第 " + bm.LevelDef.Index + " 关 · " + bm.LevelDef.Name + " (" + bm.LevelDef.Difficulty + ")";

        if (bm.Player.CanAfford(GameDB.Build("ore").BuildCost)) goldTxt.color = GameDB.ColGold;
        else goldTxt.color = GameDB.ColGold;
    }

    void UpdateTimerText()
    {
        int sec = Mathf.FloorToInt(bm.Elapsed);
        timeTxt.text = string.Format("{0:00}:{1:00}", sec / 60, sec % 60);
    }

    void UpdateWarning()
    {
        bool under = bm.BaseUnderAttack;
        float a = under ? (0.25f + 0.18f * Mathf.Sin(Time.unscaledTime * 9f)) : 0f;
        for (int i = 0; i < warningStrips.Length; i++)
        {
            var c = warningStrips[i].color;
            warningStrips[i].color = new Color(c.r, c.g, c.b, a);
        }
        if (alertText != null)
        {
            if (alertText.gameObject.activeSelf != under) alertText.gameObject.SetActive(under);
            if (under)
                alertText.color = new Color(GameDB.Red.r, GameDB.Red.g, GameDB.Red.b,
                    0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)));
        }
    }

    void UpdateButtons()
    {
        pauseLbl.text = bm.Paused ? "继续" : "暂停";
        speedTxt.text = bm.Speed + "x";
    }

    void RefreshAll()
    {
        SelectCategory(catIndex);
        RefreshSelection();
        RefreshTech();
        UpdateResourceTexts();
        UpdateTimerText();
        UpdateButtons();
    }

    void RefreshBuildButtons()
    {
        foreach (var e in entries)
        {
            if (!e.go.activeSelf) continue;
            bool locked = e.def.NeedsTech && !bm.Player.ArrowArrayUnlocked;
            bool afford = bm.Player.CanAfford(e.def.BuildCost);
            bool placing = bm.PlaceDef == e.def;

            e.bg.color = placing ? new Color(GameDB.Accent.r, GameDB.Accent.g, GameDB.Accent.b, 0.95f) : GameDB.Panel2;
            e.btn.interactable = !locked;
            e.name.color = locked ? GameDB.TextDim : (afford ? GameDB.TextMain : GameDB.Red);
            e.cost.color = locked ? GameDB.TextDim : (afford ? GameDB.TextDim : GameDB.Red);
            e.lockText.text = locked ? "需研究" : "";
            e.cost.gameObject.SetActive(!locked);
        }
    }

    public void RefreshBuildSelection(BuildingDef def)
    {
        RefreshBuildButtons();
    }

    public void OnSelectionChanged()
    {
        RefreshSelection();
    }

    // ---------- 选中面板 ----------
    void RefreshSelection()
    {
        var sel = bm.Selected;
        if (sel == null) { selPanel.SetActive(false); return; }
        selPanel.SetActive(true);

        var b = sel as Building;
        if (b != null)
        {
            selTitle.text = b.Def.Name + "  Lv." + b.Level;
            selTitle.color = GameDB.FactionColor(b.Faction);

            string info = "阵营：" + (b.Faction == Faction.Player ? "我方" : "敌方") + "\n";
            info += "生命：" + Mathf.CeilToInt(Mathf.Max(0f, b.Hp)) + " / " + Mathf.CeilToInt(b.MaxHp) + "\n";
            if (b.Def.Category == TowerCategory.Resource)
            {
                string y = "";
                for (int i = 0; i < 4; i++)
                    if (b.Def.Yield[i] > 0) y += (i == 0 ? b.YieldAmount(ResourceType.Gold) + "金 " : i == 1 ? b.YieldAmount(ResourceType.Ore) + "矿 " : i == 2 ? b.YieldAmount(ResourceType.Wood) + "木 " : b.YieldAmount(ResourceType.Food) + "粮 ");
                info += "产出：" + y + "\n间隔：" + b.YieldIntervalNow.ToString("0.0") + " 秒";
            }
            else if (b.Def.Category == TowerCategory.Barracks)
            {
                info += "兵种：" + GameDB.Unit(b.Def.Unit).Name + "\n";
                info += "每 " + b.SpawnIntervalNow.ToString("0.0") + " 秒出 " + b.SpawnCountNow + " 个\n";
                info += "兵种经验 Lv." + b.ExpLevel;
            }
            else if (b.Def.Category == TowerCategory.Defense || b.Def.Category == TowerCategory.Culture)
            {
                info += "伤害：" + Mathf.RoundToInt(b.Def.Damage * (1f + 0.2f * (b.Level - 1)) * bm.State(b.Faction).AttackMult) + "\n";
                info += "范围：" + b.RangeNow.ToString("0.0") + "   间隔：" + b.Def.AttackInterval.ToString("0.0") + " 秒";
            }
            else
            {
                info += "大本营等级决定其他塔的升级上限";
            }
            selInfo.text = info;

            bool mine = b.Faction == Faction.Player;
            bool isBase = b.Def.IsBase;

            upgBtn.gameObject.SetActive(mine && !isBase);
            sellBtn.gameObject.SetActive(mine && !isBase);
            techBtn.gameObject.SetActive(mine && isBase);

            if (mine && !isBase)
            {
                string reason;
                bool can = b.CanUpgrade(out reason);
                upgBtn.interactable = can;
                if (b.Level >= b.MaxLevel) upgLbl.text = "已满级";
                else upgLbl.text = "升级 Lv." + (b.Level + 1) + "\n" + b.UpgradeCost.Text;
                upgLbl.fontSize = 17;
                sellLbl.text = "拆除 返还\n" + b.SellRefund.Text;
                sellLbl.fontSize = 17;
            }
        }
        else if (sel is Unit u)
        {
            selTitle.text = u.Def.Name + "  Lv." + u.Level;
            selTitle.color = GameDB.FactionColor(u.Faction);
            string info = "阵营：" + (u.Faction == Faction.Player ? "我方" : "敌方") + "\n";
            info += "生命：" + Mathf.CeilToInt(Mathf.Max(0f, u.Hp)) + " / " + Mathf.CeilToInt(u.MaxHp) + "\n";
            info += "攻击：" + u.Attack.ToString("0.0") + "   防御：" + u.Defense.ToString("0.0") + "\n";
            info += "攻速：" + u.AttackRate.ToString("0.00") + "   范围：" + u.Range.ToString("0.0") + "\n";
            info += "经验：" + Mathf.FloorToInt(u.Exp) + " / " + Mathf.FloorToInt(u.NeedExp);
            selInfo.text = info;
            upgBtn.gameObject.SetActive(false);
            sellBtn.gameObject.SetActive(false);
            techBtn.gameObject.SetActive(false);
        }
    }

    // ---------- 科技 ----------
    void ToggleTech()
    {
        bool on = !techOverlay.activeSelf;
        techOverlay.SetActive(on);
        if (on) { RefreshTech(); bm.SetPaused(true); }
        else bm.SetPaused(false);
    }

    void RefreshTech()
    {
        for (int i = 0; i < techRows.Count; i++)
        {
            var row = techRows[i];
            var tech = GameDB.Tech(row.id);
            string reason;
            bool done = bm.IsResearched(Faction.Player, row.id);
            if (done) { row.state.text = "已研究"; row.btn.interactable = false; continue; }
            if (bm.CanResearch(Faction.Player, tech, out reason))
            {
                row.btn.interactable = true;
                row.state.text = "研究";
            }
            else
            {
                row.btn.interactable = false;
                row.state.text = reason == null ? "不可研究" : reason;
                row.state.fontSize = 15;
            }
        }
    }

    // ---------- 结算 ----------
    public void ShowResult(bool win)
    {
        pauseOverlay.SetActive(false);
        techOverlay.SetActive(false);
        helpOverlay.SetActive(false);
        settingsOverlay.SetActive(false);
        resultOverlay.SetActive(true);
        resultTitle.text = win ? "胜 利" : "失 败";
        resultTitle.color = win ? GameDB.Accent : GameDB.Red;

        int sec = Mathf.FloorToInt(bm.Elapsed);
        resultStats.text =
            "本局用时：" + string.Format("{0:00}:{1:00}", sec / 60, sec % 60) + "\n" +
            "击杀数：" + bm.KillCount + "\n" +
            "建造建筑：" + bm.BuiltCount + "    拆除：" + bm.SoldCount + "\n" +
            "最高等级建筑：Lv." + bm.MaxLevelBuilt + "\n" +
            "已研究科技：" + bm.TechCount + " / 5\n" +
            "当前关卡：第 " + bm.LevelDef.Index + " 关";

        var next = FindChild(resultOverlay.transform, "nextBtn");
        if (next != null) next.gameObject.SetActive(win && bm.LevelDef.Index < 3);
    }

    Transform FindChild(Transform root, string name)
    {
        var all = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++) if (all[i].name == name) return all[i];
        return null;
    }

    public void RefreshPause()
    {
        pauseOverlay.SetActive(bm.Paused && !bm.Over);
        if (!bm.Paused) settingsOverlay.SetActive(false);
        UpdateButtons();
    }

    // ---------- 提示 ----------
    public void Toast(string msg)
    {
        for (int i = 0; i < toasts.Count; i++)
            if (toasts[i].msg == msg && Time.unscaledTime < toasts[i].until) return;
        toasts.Add(new ToastItem { msg = msg, until = Time.unscaledTime + 2.2f });
        if (toasts.Count > 3) toasts.RemoveAt(0);
        RebuildToast();
    }

    void UpdateToasts()
    {
        bool changed = false;
        for (int i = toasts.Count - 1; i >= 0; i--)
        {
            if (Time.unscaledTime >= toasts[i].until) { toasts.RemoveAt(i); changed = true; }
        }
        if (changed) RebuildToast();
    }

    void RebuildToast()
    {
        if (toasts.Count == 0) { toastText.text = ""; return; }
        string s = "";
        for (int i = 0; i < toasts.Count; i++) s += toasts[i].msg + (i < toasts.Count - 1 ? "\n" : "");
        toastText.text = s;
    }

    // ---------- 小地图刷新 ----------
    void RefreshMinimap()
    {
        float w = mapInner.rect.width, h = mapInner.rect.height;
        int di = 0;

        // 相机视野
        if (Camera.main != null)
        {
            var rig = Camera.main.GetComponent<CameraRig>();
            if (rig != null)
            {
                var vr = rig.ViewRect();
                float x1 = Mathf.InverseLerp(GameDB.WorldMinX, GameDB.WorldMaxX, vr.xMin) * w;
                float x2 = Mathf.InverseLerp(GameDB.WorldMinX, GameDB.WorldMaxX, vr.xMax) * w;
                float y1 = Mathf.InverseLerp(GameDB.WorldMinY, GameDB.WorldMaxY, vr.yMin) * h;
                float y2 = Mathf.InverseLerp(GameDB.WorldMinY, GameDB.WorldMaxY, vr.yMax) * h;
                camView.rectTransform.anchoredPosition = new Vector2(x1, y1);
                camView.rectTransform.sizeDelta = new Vector2(Mathf.Max(4f, x2 - x1), Mathf.Max(4f, y2 - y1));
            }
        }

        // 基地
        if (bm.PlayerBase != null) Plot(bm.PlayerBase.transform.position, w, h, 8f, GameDB.ColPlayer, ref di);
        if (bm.EnemyBase != null) Plot(bm.EnemyBase.transform.position, w, h, 8f, GameDB.ColEnemy, ref di);

        // 建筑
        for (int i = 0; i < bm.Buildings.Count; i++)
        {
            var b = bm.Buildings[i];
            if (!b.IsAlive || b.Def.IsBase) continue;
            Plot(b.transform.position, w, h, 5f, GameDB.FactionColor(b.Faction), ref di);
        }

        // 小兵（限制数量）
        for (int i = 0; i < bm.PlayerUnits.Count && di < dots.Count - 1; i++)
            Plot(bm.PlayerUnits[i].transform.position, w, h, 3f, GameDB.ColPlayer, ref di);
        for (int i = 0; i < bm.EnemyUnits.Count && di < dots.Count - 1; i++)
            Plot(bm.EnemyUnits[i].transform.position, w, h, 3f, GameDB.ColEnemy, ref di);

        for (int i = di; i < dots.Count; i++) if (dots[i].gameObject.activeSelf) dots[i].gameObject.SetActive(false);
    }

    void Plot(Vector3 pos, float w, float h, float size, Color color, ref int di)
    {
        if (di >= dots.Count) return;
        var d = dots[di++];
        d.gameObject.SetActive(true);
        float nx = Mathf.InverseLerp(GameDB.WorldMinX, GameDB.WorldMaxX, pos.x);
        float ny = Mathf.InverseLerp(GameDB.WorldMinY, GameDB.WorldMaxY, pos.y);
        d.rectTransform.anchoredPosition = new Vector2(nx * w, ny * h);
        d.rectTransform.sizeDelta = new Vector2(size, size);
        d.color = color;
    }
}
