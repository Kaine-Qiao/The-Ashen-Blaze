using UnityEngine;

/// <summary>
/// 全部界面：主菜单、选关、自由对战、资源栏、建造栏、选中信息、血条、设置、暂停与结算。
/// 用 IMGUI 画，不依赖 Canvas 预制体。全中文。
/// </summary>
public class HUD : MonoBehaviour
{
    public static HUD I { get; private set; }

    enum MenuPage { Main, Levels, Free, Net }

    GUIStyle sLabel, sSmall, sWrap, sTitle, sSub, sBtn, sBtnC, sBtnOn, sPrimary, sCenter, sCardTitle, sCard, sBtnS;
    bool stylesReady;
    bool settingsOpen;
    MenuPage page = MenuPage.Main;
    string joinIp = "127.0.0.1";

    static Texture2D white;

    static readonly BuildingKind[] BuildOrder =
    {
        BuildingKind.Barracks, BuildingKind.ArrowTower, BuildingKind.CannonTower,
        BuildingKind.Farm, BuildingKind.LumberMill, BuildingKind.Quarry, BuildingKind.GoldMine
    };

    public static bool SettingsOpen { get; private set; }

    static Texture2D White
    {
        get
        {
            if (white == null)
            {
                white = new Texture2D(1, 1);
                white.SetPixel(0, 0, Color.white);
                white.Apply();
            }
            return white;
        }
    }

    // ------------------------------------------------------------------ 区域

    static Rect ResourceRect => new Rect(10f, 10f, 320f, 134f);
    static Rect BuildRect => new Rect(Screen.width - 246f, 10f, 236f, Screen.height - 20f);
    static Rect BuildButtonRect => new Rect(Screen.width - 138f, 58f, 124f, 50f);
    static Rect TopBarRect => new Rect(Screen.width * 0.5f - 200f, 8f, 400f, 40f);

    // 属性框跟着鼠标走，贴在鼠标右边（放不下就翻到左边）
    const float InfoW = 356f;
    const float InfoH = 272f;
    Rect infoRect;
    bool infoValid;
    Vector2 mouseGui;           // 本帧鼠标位置（GUI 坐标），只在弹出时用来定一次位
    int mouseFrame = -1;
    bool mouseReady;

    bool buildOpen;

    public static bool MouseOverUI
    {
        get
        {
            if (SettingsOpen) return true;

            var gm = GameManager.I;
            if (gm == null || gm.State != GameState.Playing) return true;

            Vector2 m = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            if (ResourceRect.Contains(m)) return true;
            if (TopBarRect.Contains(m)) return true;
            if (BuildButtonRect.Contains(m)) return true;
            if (I != null && I.buildOpen && BuildRect.Contains(m)) return true;
            if (I != null && I.infoValid && I.infoRect.Contains(m)) return true;
            return false;
        }
    }

    void Awake()
    {
        I = this;
        GameSettings.Load();
    }

    /// <summary>联机中断时把玩家带回局域网页并显示原因</summary>
    public void ReturnToNetPage(string message)
    {
        page = MenuPage.Net;
        if (NetSession.I != null) NetSession.I.statusText = message;
    }

    void Update()
    {
        var gm = GameManager.I;
        if (gm == null || gm.State != GameState.Playing) { buildOpen = false; return; }

        if (Input.GetKeyDown(KeyCode.B)) buildOpen = !buildOpen;
        if (HUD.MouseOverUI) return;

        for (int i = 0; i < BuildOrder.Length; i++)
        {
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)) && BuildingPlacer.I != null)
            {
                BuildingPlacer.I.Selected = BuildOrder[i];
                buildOpen = false;
            }
        }
    }

    void InitStyles()
    {
        if (stylesReady) return;
        UITheme.Init();

        sLabel = new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true };
        sLabel.normal.textColor = UITheme.Text;

        sSmall = new GUIStyle(GUI.skin.label) { fontSize = 12, richText = true };
        sSmall.normal.textColor = UITheme.TextDim;

        sWrap = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true, richText = true };
        sWrap.normal.textColor = UITheme.TextDim;

        sTitle = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        sTitle.normal.textColor = UITheme.AccentSoft;

        sSub = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter, richText = true };
        sSub.normal.textColor = UITheme.TextDim;

        sCenter = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleCenter, richText = true };
        sCenter.normal.textColor = UITheme.TextDim;

        sCardTitle = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        sCardTitle.normal.textColor = UITheme.Text;

        sBtn = new GUIStyle(GUI.skin.button)
        {
            fontSize = 13,
            wordWrap = true,
            richText = true,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(10, 10, 5, 5),
            margin = new RectOffset(2, 2, 2, 2)
        };
        Skin(sBtn);

        sBtnC = new GUIStyle(sBtn) { alignment = TextAnchor.MiddleCenter };

        // 小号按钮：属性栏里的升级 / 拆除 / 出兵
        sBtnS = new GUIStyle(sBtnC)
        {
            fontSize = 11,
            padding = new RectOffset(4, 4, 3, 3),
            margin = new RectOffset(2, 2, 1, 1)
        };
        Skin(sBtnS);

        sPrimary = new GUIStyle(sBtnC) { fontSize = 15, fontStyle = FontStyle.Bold, wordWrap = false };
        sPrimary.normal.background = UITheme.AccentTex;
        sPrimary.hover.background = UITheme.AccentTex;
        sPrimary.active.background = UITheme.AccentTex;
        sPrimary.focused.background = UITheme.AccentTex;
        sPrimary.normal.textColor = new Color(0.14f, 0.10f, 0.05f);
        sPrimary.hover.textColor = new Color(0.05f, 0.04f, 0.02f);
        sPrimary.active.textColor = new Color(0f, 0f, 0f);

        sBtnOn = new GUIStyle(sBtn);
        Skin(sBtnOn);
        sBtnOn.normal.background = UITheme.BtnDownTex;
        sBtnOn.hover.background = UITheme.BtnDownTex;
        sBtnOn.active.background = UITheme.BtnDownTex;
        sBtnOn.normal.textColor = UITheme.Accent;
        sBtnOn.hover.textColor = UITheme.Accent;

        sCard = new GUIStyle(GUI.skin.box)
        {
            padding = new RectOffset(10, 10, 8, 10),
            margin = new RectOffset(4, 4, 0, 0),
            border = new RectOffset(0, 0, 0, 0)
        };
        sCard.normal.background = UITheme.BtnTex;

        stylesReady = true;
    }

    /// <summary>统一按钮三态底色；GUI.enabled=false 时走 onNormal（暗底灰字）</summary>
    static void Skin(GUIStyle s)
    {
        s.border = new RectOffset(0, 0, 0, 0);
        s.normal.background = UITheme.BtnTex;
        s.hover.background = UITheme.BtnHoverTex;
        s.active.background = UITheme.BtnDownTex;
        s.focused.background = UITheme.BtnTex;
        s.onNormal.background = UITheme.BtnOffTex;
        s.onHover.background = UITheme.BtnOffTex;
        s.onActive.background = UITheme.BtnOffTex;
        s.normal.textColor = UITheme.Text;
        s.hover.textColor = UITheme.AccentSoft;
        s.active.textColor = UITheme.Accent;
        s.focused.textColor = UITheme.Text;
        s.onNormal.textColor = UITheme.TextDim;
        s.onHover.textColor = UITheme.TextDim;
        s.onActive.textColor = UITheme.TextDim;
    }

    void OnGUI()
    {
        InitStyles();
        GUI.depth = 0;
        SettingsOpen = settingsOpen;
        RefreshMouse();

        // 点界面时给个轻提示音
        if (Event.current != null && Event.current.type == EventType.MouseDown &&
            Event.current.button == 0 && MouseOverUI)
            GameAudio.Click();

        var gm = GameManager.I;
        if (gm == null) return;

        if (gm.State == GameState.Menu)
        {
            if (settingsOpen) { DrawSettings(); return; }
            if (page == MenuPage.Levels) DrawLevelSelect();
            else if (page == MenuPage.Free) DrawFreeSetup();
            else if (page == MenuPage.Net) DrawNetSetup();
            else DrawMainMenu();
            return;
        }

        // 打开设置时，底下的面板不画，避免 IMGUI 点击穿透
        if (!settingsOpen)
        {
            DrawResources();
            DrawTopBar();
            DrawBuildPanel();
            DrawModeHint();
            DrawInfo();
            DrawWorldBars();
            DrawSelectionBox();
        }

        if (gm.State == GameState.Paused && !settingsOpen) DrawPause();
        if (gm.State == GameState.Victory) DrawResult(true);
        if (gm.State == GameState.Defeat) DrawResult(false);

        if (settingsOpen) DrawSettings();
    }

    // ------------------------------------------------------------------ 通用

    void Dim()
    {
        GUI.color = new Color(0.02f, 0.02f, 0.025f, 0.74f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), White);
        GUI.color = Color.white;
    }

    void Panel(Rect r)
    {
        // 硬投影：像素风不用虚化，直接错位一块黑
        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        GUI.DrawTexture(new Rect(r.x + 5f, r.y + 5f, r.width, r.height), White);
        GUI.color = Color.white;

        // 纯色底
        GUI.DrawTexture(r, UITheme.PanelTex);

        // 双层边框：外深内亮
        GUI.color = UITheme.Border;
        GUI.DrawTexture(new Rect(r.x, r.y, r.width, 2f), White);
        GUI.DrawTexture(new Rect(r.x, r.yMax - 2f, r.width, 2f), White);
        GUI.DrawTexture(new Rect(r.x, r.y, 2f, r.height), White);
        GUI.DrawTexture(new Rect(r.xMax - 2f, r.y, 2f, r.height), White);

        GUI.color = new Color(1f, 0.78f, 0.42f, 0.28f);
        GUI.DrawTexture(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, 1f), White);
        GUI.DrawTexture(new Rect(r.x + 2f, r.yMax - 3f, r.width - 4f, 1f), White);
        GUI.DrawTexture(new Rect(r.x + 2f, r.y + 2f, 1f, r.height - 4f), White);
        GUI.DrawTexture(new Rect(r.xMax - 3f, r.y + 2f, 1f, r.height - 4f), White);
        GUI.color = Color.white;

        // 顶部橙色高光条
        GUI.DrawTexture(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, 3f), UITheme.AccentTex);
    }

    static string Fmt(float sec)
    {
        int s = Mathf.Max(0, Mathf.FloorToInt(sec));
        return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
    }

    string ModeTitle()
    {
        var gm = GameManager.I;
        if (gm == null) return "";
        if (gm.IsNetMode)
            return "局域网对战 · " + (NetSession.MyTeam == Defs.PlayerTeam ? "蓝方" : "红方");
        if (gm.IsLevelMode && gm.Level != null)
            return "第 " + (gm.LevelIndex + 1) + " 关 · " + gm.Level.name;
        return "自由对战 · " + (gm.FreeDifficulty <= 0 ? "简单" : gm.FreeDifficulty == 1 ? "普通" : "困难");
    }

    // ------------------------------------------------------------------ 菜单

    void Divider(float width)
    {
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        var r = GUILayoutUtility.GetRect(width, 2f, GUILayout.Width(width));
        GUI.color = new Color(1f, 0.78f, 0.42f, 0.45f);
        GUI.DrawTexture(r, White);
        GUI.color = Color.white;
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
    }

    void DrawMainMenu()
    {
        Dim();
        var box = new Rect(Screen.width * 0.5f - 240f, Screen.height * 0.5f - 262f, 480f, 524f);
        Panel(box);

        GUILayout.BeginArea(new Rect(box.x + 26, box.y + 22, box.width - 52, box.height - 44));
        GUILayout.Label("灰烬之焰", sTitle, GUILayout.Height(56));
        GUILayout.Label("横版对战 · 拆掉敌方大本营即胜利", sCenter, GUILayout.Height(22));
        GUILayout.Space(8);
        Divider(190f);
        GUILayout.Space(10);
        GUILayout.Label("战役进度　<color=#f0c75a><b>" + Progress.Cleared + " / " + LevelLibrary.Count + "</b></color> 关", sSub, GUILayout.Height(22));
        GUILayout.Space(16);

        if (GUILayout.Button("战　役", sPrimary, GUILayout.Height(48))) page = MenuPage.Levels;
        GUILayout.Space(8);
        if (GUILayout.Button("自由对战", sBtnC, GUILayout.Height(40))) page = MenuPage.Free;
        GUILayout.Space(8);
        if (GUILayout.Button("局域网对战", sBtnC, GUILayout.Height(40)))
        {
            page = MenuPage.Net;
            if (NetSession.I != null && NetSession.I.phase != NetPhase.Idle) NetSession.I.Leave();
        }
        GUILayout.Space(8);
        if (GUILayout.Button("设　置", sBtnC, GUILayout.Height(34))) settingsOpen = true;
        GUILayout.Space(8);
        if (GUILayout.Button("退出游戏", sBtnC, GUILayout.Height(32))) Application.Quit();

        GUILayout.FlexibleSpace();
        GUILayout.Label("左键选择或建造，右键移动或攻击，按住左键拖拽框选", sSmall);
        GUILayout.Label("方向键 / 屏幕边缘移动镜头，滚轮缩放，F 跟随，空格暂停", sSmall);
        GUILayout.EndArea();
    }

    // ------------------------------------------------------------------ 局域网

    void DrawNetSetup()
    {
        Dim();
        var box = new Rect(Screen.width * 0.5f - 250f, Screen.height * 0.5f - 220f, 500f, 440f);
        Panel(box);

        var net = NetSession.I;
        var phase = net != null ? net.phase : NetPhase.Idle;

        GUILayout.BeginArea(new Rect(box.x + 26, box.y + 20, box.width - 52, box.height - 40));
        GUILayout.Label("局域网对战", sTitle, GUILayout.Height(50));
        GUILayout.Label("同一局域网的两台电脑：一方建房，另一方填入主机 IP 加入", sCenter, GUILayout.Height(22));
        GUILayout.Space(12);

        if (phase == NetPhase.Idle)
        {
            if (net != null && net.statusText != "")
            {
                GUI.color = new Color(1f, 0.62f, 0.55f);
                GUILayout.Label(net.statusText, sWrap, GUILayout.Height(34));
                GUI.color = Color.white;
            }
            else
            {
                GUILayout.Space(34);
            }

            GUILayout.Label("本机地址　" + NetSession.LocalAddresses() + "　端口 " + NetSession.Port, sSmall);
            GUILayout.Space(6);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("创建房间（我做主机）", sPrimary, GUILayout.Height(44)))
            {
                if (net != null) net.StartHost();
            }
            GUILayout.Space(8);
            GUILayout.BeginVertical();
            GUILayout.Label("主机 IP", sSmall);
            joinIp = GUILayout.TextField(joinIp, sBtnC, GUILayout.Height(22));
            GUILayout.EndVertical();
            if (GUILayout.Button("加入房间", sBtnC, GUILayout.Height(44), GUILayout.Width(110)))
            {
                if (net != null) net.Join(joinIp.Trim() == "" ? "127.0.0.1" : joinIp.Trim());
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label("主机点「创建房间」后，把本机地址告诉对手；对手在右边填这个 IP 再点「加入房间」。", sWrap, GUILayout.Height(48));
        }
        else if (phase == NetPhase.Listening)
        {
            GUILayout.Label("正在等待对手连接…", sLabel, GUILayout.Height(30));
            GUILayout.Label("本机地址　<color=#f0c75a><b>" + NetSession.LocalAddresses() + "</b></color>　端口 " + NetSession.Port, sLabel, GUILayout.Height(24));
            GUILayout.Space(6);
            GUILayout.Label("如果对手连不上：确认两台机在同一网段，并在 Windows 防火墙里允许本程序访问专用网络。", sWrap, GUILayout.Height(48));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("取消建房", sBtnC, GUILayout.Height(38))) { if (net != null) net.CancelLobby(); }
        }
        else if (phase == NetPhase.Connecting)
        {
            GUILayout.Label("正在连接主机…", sLabel, GUILayout.Height(30));
            GUILayout.Space(6);
            GUILayout.Label("如果一直连不上：检查 IP 是否填对、主机是否已经创建房间、防火墙是否放行。", sWrap, GUILayout.Height(48));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("取消", sBtnC, GUILayout.Height(38))) { if (net != null) net.CancelLobby(); }
        }
        else if (phase == NetPhase.Lobby)
        {
            GUILayout.Label(net != null && net.role == NetRole.Host ? "对手已连接" : "已连上主机，等待开始", sLabel, GUILayout.Height(30));
            GUILayout.Space(6);

            if (net != null && net.role == NetRole.Client)
                GUILayout.Label("你是<color=#ff8b7f> 红方 </color>（地图右侧）", sSmall);
            else
                GUILayout.Label("你是<color=#7fb8ff> 蓝方 </color>（地图左侧）", sSmall);

            GUILayout.FlexibleSpace();
            GUI.enabled = net != null && net.role == NetRole.Host;
            if (GUILayout.Button("开始对战", sPrimary, GUILayout.Height(46)))
            {
                net.StartBattleAsHost();
                page = MenuPage.Main;
            }
            GUI.enabled = true;
            if (GUILayout.Button("取消", sBtnC, GUILayout.Height(32))) { if (net != null) net.CancelLobby(); }
        }

        if (phase == NetPhase.Idle)
        {
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("返回", sBtnC, GUILayout.Height(34))) page = MenuPage.Main;
        }
        GUILayout.EndArea();
    }

    void DrawLevelSelect()
    {
        Dim();
        var box = new Rect(Screen.width * 0.5f - 470f, Screen.height * 0.5f - 280f, 940f, 560f);
        Panel(box);

        GUILayout.BeginArea(new Rect(box.x + 20, box.y + 16, box.width - 40, box.height - 32));
        GUILayout.Label("战　役", sTitle, GUILayout.Height(48));
        GUILayout.Label("按顺序解锁：通关一关才会开启下一关，进度自动保存", sCenter, GUILayout.Height(22));
        GUILayout.Space(10);

        GUILayout.BeginHorizontal();
        for (int i = 0; i < LevelLibrary.All.Length; i++) DrawLevelCard(i);
        GUILayout.EndHorizontal();

        GUILayout.FlexibleSpace();
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("返回", sBtnC, GUILayout.Height(36), GUILayout.Width(160))) page = MenuPage.Main;
        GUILayout.FlexibleSpace();
        GUILayout.Label("已通关 " + Progress.Cleared + " 关", sSmall, GUILayout.Width(120));
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }

    void DrawLevelCard(int index)
    {
        var lv = LevelLibrary.All[index];
        bool unlocked = Progress.IsUnlocked(index);
        bool cleared = Progress.IsCleared(index);
        Color state = cleared ? UITheme.Good : unlocked ? UITheme.Accent : new Color(0.38f, 0.36f, 0.33f);

        GUILayout.BeginVertical(sCard, GUILayout.Width(170), GUILayout.ExpandHeight(true));

        var strip = GUILayoutUtility.GetRect(1f, 3f, GUILayout.ExpandWidth(true));
        GUI.color = state;
        GUI.DrawTexture(strip, White);
        GUI.color = Color.white;

        GUILayout.Space(8);
        GUILayout.Label("第 " + (index + 1) + " 关", sCenter, GUILayout.Height(18));
        GUILayout.Label(lv.name, sCardTitle, GUILayout.Height(26));
        GUILayout.Label("难度 <color=#e3b565>" + lv.DifficultyText() + "</color>", sCenter, GUILayout.Height(18));
        GUILayout.Space(6);
        GUILayout.Label(lv.intro, sWrap, GUILayout.Height(94));
        GUILayout.Space(4);
        GUILayout.Label("<color=#e3b565>目标</color>\n" + lv.TargetText(), sCenter, GUILayout.Height(38));
        GUILayout.FlexibleSpace();

        GUILayout.Space(6);
        if (cleared) GUILayout.Label("<color=#8fd984>● 已通关</color>", sCenter, GUILayout.Height(18));
        else if (!unlocked) GUILayout.Label("● 未解锁", sCenter, GUILayout.Height(18));
        else GUILayout.Label("<color=#f0c75a>● 可挑战</color>", sCenter, GUILayout.Height(18));

        GUILayout.Space(4);
        GUI.enabled = unlocked;
        if (GUILayout.Button(unlocked ? (cleared ? "再次挑战" : "开　始") : "未解锁",
                             unlocked && !cleared ? sPrimary : sBtnC, GUILayout.Height(34)))
            GameManager.I.StartLevel(index);
        GUI.enabled = true;

        GUILayout.EndVertical();
    }

    void DrawFreeSetup()
    {
        Dim();
        var box = new Rect(Screen.width * 0.5f - 230f, Screen.height * 0.5f - 170f, 460f, 340f);
        Panel(box);

        GUILayout.BeginArea(new Rect(box.x + 26, box.y + 20, box.width - 52, box.height - 40));
        GUILayout.Label("自由对战", sTitle, GUILayout.Height(50));
        GUILayout.Label("单局对战，不记录进度", sCenter, GUILayout.Height(22));
        GUILayout.Space(18);

        GUILayout.Label("电脑难度", sSmall);
        GUILayout.BeginHorizontal();
        string[] names = { "简单", "普通", "困难" };
        for (int i = 0; i < 3; i++)
        {
            bool on = GameManager.I.FreeDifficulty == i;
            GUI.color = on ? new Color(1f, 0.9f, 0.5f) : Color.white;
            if (GUILayout.Button(names[i], on ? sBtnOn : sBtnC, GUILayout.Height(34))) GameManager.I.FreeDifficulty = i;
            GUI.color = Color.white;
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(18);
        if (GUILayout.Button("开始对战", sPrimary, GUILayout.Height(46))) GameManager.I.StartFreeBattle(GameManager.I.FreeDifficulty);

        GUILayout.FlexibleSpace();
        if (GUILayout.Button("返回", sBtnC, GUILayout.Height(34))) page = MenuPage.Main;
        GUILayout.EndArea();
    }

    // ------------------------------------------------------------------ 顶部

    void DrawResources()
    {
        var gm = GameManager.I;
        Panel(ResourceRect);
        GUILayout.BeginArea(new Rect(ResourceRect.x + 10, ResourceRect.y + 6, ResourceRect.width - 20, ResourceRect.height - 12));

        GUILayout.Label("<b>" + ModeTitle() + "</b>", sLabel);

        var e = Economy.I;
        if (e != null)
        {
            int myTeam = NetSession.MyTeam;
            for (int i = 0; i < 4; i++)
            {
                var k = (ResKind)i;
                int v = e.Get(myTeam, k);
                int inc = 0;
                var all = Registry.I.All;
                for (int j = 0; j < all.Count; j++)
                    if (all[j].team == myTeam && all[j].IsAlive && all[j].Def.income > 0 && all[j].Def.res == k)
                        inc += all[j].Def.income;

                if (i % 2 == 0) GUILayout.BeginHorizontal();
                string txt = "<color=" + Defs.ResHex(k) + ">■</color> " + Defs.ResCN(k) + "  <b>" + v + "</b>";
                if (inc > 0) txt += "  <color=#8fc06a>+" + inc + "/秒</color>";
                GUILayout.Label(txt, sSmall, GUILayout.Width(145));
                if (i % 2 == 1) GUILayout.EndHorizontal();
            }
        }

        float shown = GameManager.I.IsNetMode && NetSession.IsClient ? GameManager.I.NetClock : gm.PlayTime;
        string line = "时间  " + Fmt(shown);
        if (gm.RemainTime > 0f)
            line += "　　剩余  " + Fmt(gm.RemainTime);
        GUILayout.Label(line, sSmall);
        if (gm.Level != null) GUILayout.Label("目标  " + gm.Level.TargetText(), sSmall);

        GUILayout.EndArea();
    }

    void DrawTopBar()
    {
        var gm = GameManager.I;
        GUILayout.BeginArea(TopBarRect);
        GUILayout.BeginHorizontal();

        if (gm.IsNetMode)
        {
            GUILayout.Label(NetSession.IsClient ? "红方" : "蓝方", sBtnC, GUILayout.Width(52), GUILayout.Height(32));
            GUI.color = new Color(0.62f, 0.92f, 0.62f);
            GUILayout.Label("对战中", sBtnC, GUILayout.Width(64), GUILayout.Height(32));
            GUI.color = Color.white;
        }
        else
        {
            if (GUILayout.Button(gm.State == GameState.Paused ? "继续" : "暂停", sBtnC, GUILayout.Height(32)))
                gm.TogglePause();
        }

        if (GUILayout.Button("设置", sBtnC, GUILayout.Height(32)))
        {
            if (gm.State == GameState.Playing && !gm.IsNetMode) gm.TogglePause();   // 打开设置时先暂停
            settingsOpen = true;
        }
        if (GUILayout.Button(gm.IsNetMode ? "退出对战" : gm.IsLevelMode ? "返回选关" : "返回主菜单", sBtnC, GUILayout.Height(32)))
        {
            bool wasNet = gm.IsNetMode;
            gm.BackToMenu();
            if (wasNet) page = MenuPage.Net;
            else page = gm.IsLevelMode ? MenuPage.Levels : MenuPage.Main;
        }
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }

    // ------------------------------------------------------------------ 建造栏

    void DrawBuildPanel()
    {
        var placer = BuildingPlacer.I;

        // 收起状态：右侧只留一个按钮，别挡地图
        if (!buildOpen)
        {
            bool picking = placer != null && placer.IsBuilding;
            GUI.color = picking ? new Color(1f, 0.88f, 0.55f) : Color.white;
            if (GUI.Button(BuildButtonRect, picking ? "建造中\n[B] 取消" : "建造\n[B]", sPrimary))
                buildOpen = true;
            GUI.color = Color.white;
            return;
        }

        Panel(BuildRect);
        GUILayout.BeginArea(new Rect(BuildRect.x + 8, BuildRect.y + 8, BuildRect.width - 16, BuildRect.height - 16));

        GUILayout.BeginHorizontal();
        GUILayout.Label("<b>建造</b>", sLabel);
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("收起", sBtnC, GUILayout.Width(56), GUILayout.Height(24)))
        {
            buildOpen = false;
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
            return;
        }
        GUILayout.EndHorizontal();

        var hq = Registry.I.FindHQ(NetSession.MyTeam);
        int hqLevel = hq != null ? hq.level : 1;
        GUILayout.Label("大本营 " + hqLevel + " 级　　建造范围：己方半场", sSmall);

        for (int i = 0; i < BuildOrder.Length; i++)
        {
            var kind = BuildOrder[i];
            var def = Defs.B(kind);
            bool unlocked = hqLevel >= def.unlockHqLevel;
            bool afford = Economy.I.CanAfford(NetSession.MyTeam, def.cost);
            bool on = placer != null && placer.Selected.HasValue && placer.Selected.Value == kind;

            GUI.enabled = unlocked && afford;
            GUI.color = on ? new Color(1f, 0.92f, 0.55f) : (unlocked && afford ? Color.white : new Color(0.62f, 0.62f, 0.62f));
            string text = (i + 1) + ".  " + def.cn + "  <color=#9b958b>" + def.w + "×" + def.h + "</color>\n" + Defs.CostRich(def.cost);
            if (!unlocked) text += "\n<color=#e07a6a>需要大本营 " + def.unlockHqLevel + " 级</color>";

            if (GUILayout.Button(text, on ? sBtnOn : sBtn, GUILayout.Height(52)))
            {
                if (placer != null)
                {
                    placer.Selected = kind;
                    buildOpen = false;      // 选完就收起来，露出地图
                }
            }
            GUI.enabled = true;
            GUI.color = Color.white;
        }

        if (placer != null && placer.IsBuilding)
        {
            GUILayout.Space(4);
            GUILayout.Label(placer.Reason == "" ? "左键放置，右键取消" : placer.Reason, sSmall);
        }

        GUILayout.FlexibleSpace();
        GUILayout.Label("方向键或屏幕边缘移动\n滚轮缩放\nF 跟随　空格暂停　B 收起本栏", sSmall);
        GUILayout.EndArea();
    }

    // ------------------------------------------------------------------ 模式提示

    /// <summary>顶栏下方的一条状态提示：正在放建筑时告诉你怎么取消</summary>
    void DrawModeHint()
    {
        var placer = BuildingPlacer.I;
        if (placer == null || !placer.IsBuilding) return;

        var r = new Rect(Screen.width * 0.5f - 200f, 52f, 400f, 28f);
        Panel(r);
        sCenter.normal.textColor = new Color(1f, 0.86f, 0.55f);
        GUI.Label(new Rect(r.x + 6f, r.y + 5f, r.width - 12f, 18f), "建造模式：左键放置，右键取消", sCenter);
        sCenter.normal.textColor = UITheme.TextDim;
    }

    // ------------------------------------------------------------------ 选中信息

    /// <summary>
    /// 每帧缓存一次鼠标位置。OnGUI 一帧内会被 Layout / Repaint 等多个事件各调一次，
    /// 用同一份坐标才能保证两种事件算出来的矩形完全一致（否则 IMGUI 会错位、闪烁）。
    /// </summary>
    void RefreshMouse()
    {
        if (Time.frameCount == mouseFrame) return;
        mouseFrame = Time.frameCount;

        var p = Input.mousePosition;
        // 鼠标不在 Game 视图里时编辑器会给 (0,0)，这时保留上一次的位置
        if (p.x != 0f || p.y != 0f || !mouseReady)
        {
            mouseGui = new Vector2(p.x, Screen.height - p.y);
            mouseReady = true;
        }
    }

    /// <summary>
    /// 属性框定位：只在刚弹出来的那一帧贴着鼠标旁边定一次位，之后就定死不动，
    /// 方便鼠标从容地移过去点升级 / 拆除。
    /// </summary>
    void PlaceInfoRect()
    {
        Vector2 mp = mouseGui;

        float rightX = mp.x + 18f;
        float leftX = mp.x - InfoW - 18f;
        // 右边放不下、左边放得下，就翻到鼠标左侧
        bool useLeft = (rightX + InfoW > Screen.width - 8f) && (leftX >= 8f);

        float x = useLeft ? leftX : rightX;
        x = Mathf.Clamp(x, 8f, Mathf.Max(8f, Screen.width - InfoW - 8f));

        float y = mp.y - 14f;
        y = Mathf.Clamp(y, 8f, Mathf.Max(8f, Screen.height - InfoH - 8f));

        infoRect = new Rect(x, y, InfoW, InfoH);
        infoValid = true;
    }

    /// <summary>位置已经定住了，只保证窗口缩放后它还在屏幕内</summary>
    void ClampInfoRect()
    {
        if (!infoValid) return;
        float x = Mathf.Clamp(infoRect.x, 8f, Mathf.Max(8f, Screen.width - InfoW - 8f));
        float y = Mathf.Clamp(infoRect.y, 8f, Mathf.Max(8f, Screen.height - InfoH - 8f));
        if (x != infoRect.x || y != infoRect.y) infoRect = new Rect(x, y, InfoW, InfoH);
    }

    void DrawInfo()
    {
        var sel = SelectionManager.I;
        if (sel == null || (sel.SelectedUnits.Count == 0 && sel.SelectedBuilding == null))
        {
            infoValid = false;
            return;
        }

        // 弹出的第一帧定一次位，之后就定死
        if (!infoValid) PlaceInfoRect();
        else ClampInfoRect();

        Panel(infoRect);
        GUILayout.BeginArea(new Rect(infoRect.x + 10, infoRect.y + 8, infoRect.width - 20, infoRect.height - 16));

        if (sel.SelectedBuilding != null)
        {
            var b = sel.SelectedBuilding;
            var d = b.Def;
            GUILayout.Label("<b>" + d.cn + "　" + b.level + " 级</b>", sLabel);
            GUILayout.Label("生命 " + b.hp + " / " + b.maxHp + "　　护甲 " + d.armor, sSmall);
            if (d.income > 0) GUILayout.Label("产出 " + d.income + " " + Defs.ResCN(d.res) + "/秒", sSmall);
            if (d.rangeCells > 0)
                GUILayout.Label("射程 " + (d.rangeCells * GridMap.I.CellSize) + " 米　　伤害 " +
                                Mathf.RoundToInt(d.dmg * b.AttackMul) + "，每 " + d.interval + " 秒", sSmall);
            if (d.isBarracks)
            {
                if (b.level > 1)
                    GUILayout.Label("出兵等级 " + b.level + "：士兵生命 +" + Mathf.RoundToInt(d.hpPerLevel * 100f * (b.level - 1)) +
                                    "%，攻击 +" + Mathf.RoundToInt(d.dmgPerLevel * 100f * (b.level - 1)) + "%", sSmall);
                else
                    GUILayout.Label("出兵等级 1：基础数值", sSmall);
            }

            DrawBuildingActions(b);

            if (b.kind == BuildingKind.Barracks) DrawBarracksPanel(b);
        }
        else if (sel.SelectedUnits.Count > 0)
        {
            var u = sel.SelectedUnits[0];
            if (u == null || !u.IsAlive)
            {
                GUILayout.Label("单位已阵亡", sLabel);
            }
            else
            {
                GUILayout.Label("<b>" + u.Def.cn + "</b>　" + u.tier + " 级　共 " + sel.SelectedUnits.Count + " 个", sLabel);
                GUILayout.Label("生命 " + u.hp + " / " + u.maxHp + "　　伤害 " + u.Attack + "　　射程 " + u.Def.range + " 米", sSmall);
                GUILayout.Label("护甲 " + u.Def.armor + "　　暴击 " + Mathf.RoundToInt(u.Def.crit * 100) + "%　　闪避 " + Mathf.RoundToInt(u.Def.dodge * 100) + "%", sSmall);
                GUILayout.Label("右键：移动 / 攻击目标", sSmall);
            }
        }

        GUILayout.EndArea();
    }

    /// <summary>属性栏底部：升级（小按钮）+ 拆除（只有自己的非大本营能拆）</summary>
    void DrawBuildingActions(PlacedBuilding b)
    {
        var placer = BuildingPlacer.I;
        if (placer == null) return;
        var d = b.Def;

        GUILayout.Space(4);

        bool canUp = placer.CanUpgrade(b);
        bool canDemolish = b.kind != BuildingKind.Headquarters && b.team == NetSession.MyTeam;

        GUILayout.BeginHorizontal();

        GUI.enabled = canUp;
        if (canUp)
        {
            var cost = placer.UpgradeCost(b);
            if (GUILayout.Button("升级 " + (b.level + 1) + " 级　" + Defs.CostRich(cost), sBtnS, GUILayout.Height(24)))
                placer.Upgrade(b);
        }
        else
        {
            GUILayout.Label("<color=#8c8478>已满级</color>", sSmall, GUILayout.Width(90));
        }
        GUI.enabled = true;

        GUI.enabled = canDemolish;
        GUI.color = new Color(1f, 0.72f, 0.62f);
        if (GUILayout.Button("拆除　返还一半", sBtnS, GUILayout.Height(24), GUILayout.Width(104)))
        {
            placer.Demolish(b);                 // 按下去就拆，不进模式
            if (SelectionManager.I != null) SelectionManager.I.ClearSelection();
            GameAudio.Click();
        }
        GUI.color = Color.white;
        GUI.enabled = true;

        GUILayout.EndHorizontal();

        if (canUp)
        {
            string up = "生命 +" + Mathf.RoundToInt(d.hpPerLevel * 100f) + "%";
            if (d.rangeCells > 0) up += "，伤害 +" + Mathf.RoundToInt(d.dmgPerLevel * 100f) + "%";
            else if (d.isBarracks) up += "，出兵 +" + Mathf.RoundToInt(d.dmgPerLevel * 100f) + "%";
            GUILayout.Label("<color=#9b958b>升级后：" + up + "</color>", sSmall);
        }
    }

    void DrawBarracksPanel(PlacedBuilding b)
    {
        var rt = b.rt;
        if (rt == null) return;

        GUILayout.Space(2);
        GUILayout.Label("<b>生产</b>　队列 " + rt.QueueCount + " / " + rt.QueueMax, sSmall);

        GUILayout.BeginHorizontal();
        for (int i = 0; i < Defs.Units.Length; i++)
        {
            var ud = Defs.Units[i];
            bool unlocked = b.level >= ud.unlockBarracksLevel;
            bool afford = Economy.I.CanAfford(NetSession.MyTeam, ud.cost);
            GUI.enabled = unlocked && afford && rt.QueueCount < rt.QueueMax;
            if (GUILayout.Button(ud.cn + "\n" + Defs.CostRich(ud.cost), sBtnS, GUILayout.Height(40)))
                rt.Enqueue(ud.kind);
            GUI.enabled = true;
        }
        GUILayout.EndHorizontal();

        if (rt.QueueCount > 0)
        {
            string q = "队列：";
            for (int i = 0; i < rt.queue.Count; i++) q += Defs.U(rt.queue[i]).cn + " ";
            GUILayout.Label(q, sSmall);
            if (GUILayout.Button("取消最后一个", sBtnS, GUILayout.Height(22), GUILayout.Width(90)))
                rt.CancelQueue(rt.queue.Count - 1);
        }
    }

    // ------------------------------------------------------------------ 世界血条

    void DrawWorldBars()
    {
        if (!GameSettings.ShowHealthBars) return;

        var cam = Camera.main;
        if (cam == null) return;

        var all = Registry.I.All;
        for (int i = 0; i < all.Count; i++)
        {
            var b = all[i];
            if (!b.IsAlive) continue;

            var g = GridMap.I;
            Vector3 top = new Vector3(b.Center.x, g.Origin.y + (b.min.y + b.Def.h) * g.CellSize + 0.4f, g.PlaneZ - 0.6f);
            Vector3 sp = cam.WorldToScreenPoint(top);
            if (sp.z < 0) continue;

            float w = Mathf.Clamp(b.Def.w * 26f, 26f, 90f);
            Rect r = new Rect(sp.x - w * 0.5f, Screen.height - sp.y - 8f, w, 5f);

            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), White);
            GUI.color = b.team == NetSession.MyTeam ? new Color(0.35f, 0.75f, 1f) : new Color(1f, 0.42f, 0.38f);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01((float)b.hp / b.maxHp), r.height), White);
            GUI.color = Color.white;
        }

        var sel = SelectionManager.I;
        if (sel != null && sel.SelectedUnits.Count > 0)
        {
            for (int i = 0; i < sel.SelectedUnits.Count; i++)
            {
                var u = sel.SelectedUnits[i];
                if (u == null || !u.IsAlive) continue;
                Vector3 sp = cam.WorldToScreenPoint(u.Center + new Vector3(0f, 1.4f, 0f));
                if (sp.z < 0) continue;
                Rect r = new Rect(sp.x - 16f, Screen.height - sp.y - 6f, 32f, 4f);
                GUI.color = new Color(0f, 0f, 0f, 0.7f);
                GUI.DrawTexture(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), White);
                GUI.color = new Color(0.4f, 1f, 0.5f);
                GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01((float)u.hp / u.maxHp), r.height), White);
                GUI.color = Color.white;
            }
        }
    }

    void DrawSelectionBox()
    {
        var sel = SelectionManager.I;
        if (sel == null || !sel.IsDragging) return;
        var r = sel.DragGuiRect;
        GUI.color = new Color(0.35f, 1f, 0.6f, 0.18f);
        GUI.DrawTexture(r, White);
        GUI.color = new Color(0.35f, 1f, 0.6f, 0.9f);
        GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1f), White);
        GUI.DrawTexture(new Rect(r.x, r.yMax, r.width, 1f), White);
        GUI.DrawTexture(new Rect(r.x, r.y, 1f, r.height), White);
        GUI.DrawTexture(new Rect(r.xMax, r.y, 1f, r.height), White);
        GUI.color = Color.white;
    }

    // ------------------------------------------------------------------ 弹窗

    void DrawPause()
    {
        var gm = GameManager.I;
        Dim();
        var box = new Rect(Screen.width * 0.5f - 190f, Screen.height * 0.5f - 165f, 380f, 330f);
        Panel(box);
        GUILayout.BeginArea(new Rect(box.x + 20, box.y + 20, box.width - 40, box.height - 40));
        GUILayout.Label("已暂停", sTitle, GUILayout.Height(54));
        if (gm.Level != null) GUILayout.Label(ModeTitle(), sCenter, GUILayout.Height(22));
        if (GUILayout.Button("继续", sBtnC, GUILayout.Height(38))) gm.TogglePause();
        if (GUILayout.Button("设置", sBtnC, GUILayout.Height(32))) settingsOpen = true;
        if (GUILayout.Button(gm.IsLevelMode ? "重新开始本关" : "重新开始", sBtnC, GUILayout.Height(32))) gm.RestartCurrent();
        if (GUILayout.Button(gm.IsLevelMode ? "返回选关" : "返回主菜单", sBtnC, GUILayout.Height(32)))
        {
            gm.BackToMenu();
            page = gm.IsLevelMode ? MenuPage.Levels : MenuPage.Main;
        }
        GUILayout.EndArea();
    }

    void DrawResult(bool win)
    {
        var gm = GameManager.I;
        Dim();
        var box = new Rect(Screen.width * 0.5f - 220f, Screen.height * 0.5f - 150f, 440f, 300f);
        Panel(box);

        GUILayout.BeginArea(new Rect(box.x + 24, box.y + 20, box.width - 48, box.height - 40));
        sTitle.normal.textColor = win ? new Color(0.55f, 1f, 0.6f) : new Color(1f, 0.5f, 0.45f);
        GUILayout.Label(win ? "胜　利" : "失　败", sTitle, GUILayout.Height(58));
        sTitle.normal.textColor = UITheme.AccentSoft;

        if (win)
        {
            if (gm.IsNetMode)
                GUILayout.Label("局域网对战胜利", sSub, GUILayout.Height(26));
            else if (gm.IsLevelMode && gm.Level != null)
                GUILayout.Label("第 " + (gm.LevelIndex + 1) + " 关《" + gm.Level.name + "》已通关", sSub, GUILayout.Height(26));
            else
                GUILayout.Label("自由对战胜利", sSub, GUILayout.Height(26));
        }
        else
        {
            if (gm.IsNetMode)
                GUILayout.Label("对方拆掉了你的大本营", sSub, GUILayout.Height(26));
            else
                GUILayout.Label(gm.IsLevelMode ? "我方大本营被摧毁，本关失败" : "我方大本营被摧毁", sSub, GUILayout.Height(26));
        }

        GUILayout.Label("用时  " + Fmt(gm.PlayTime), sCenter, GUILayout.Height(22));
        GUILayout.Space(10);

        if (!gm.IsNetMode)
        {
            bool hasNext = win && gm.IsLevelMode && gm.LevelIndex + 1 < LevelLibrary.Count;
            if (hasNext)
            {
                if (GUILayout.Button("下一关：第 " + (gm.LevelIndex + 2) + " 关　" + LevelLibrary.All[gm.LevelIndex + 1].name, sPrimary, GUILayout.Height(38)))
                    gm.StartLevel(gm.LevelIndex + 1);
            }

            if (GUILayout.Button(win ? "重玩本关" : "重新挑战", sBtnC, GUILayout.Height(34))) gm.RestartCurrent();
        }

        if (GUILayout.Button(gm.IsNetMode ? "返回局域网" : gm.IsLevelMode ? "返回选关" : "返回主菜单", sBtnC, GUILayout.Height(30)))
        {
            bool wasNet = gm.IsNetMode;
            gm.BackToMenu();
            page = wasNet ? MenuPage.Net : (gm.IsLevelMode ? MenuPage.Levels : MenuPage.Main);
        }
        GUILayout.EndArea();
    }

    // ------------------------------------------------------------------ 设置

    void DrawSettings()
    {
        Dim();
        var box = new Rect(Screen.width * 0.5f - 250f, Screen.height * 0.5f - 276f, 500f, 552f);
        Panel(box);

        GUILayout.BeginArea(new Rect(box.x + 24, box.y + 20, box.width - 48, box.height - 40));
        GUILayout.Label("设　置", sTitle, GUILayout.Height(46));
        GUILayout.Space(6);

        GUILayout.Label("分辨率（仅 16:9）", sSmall);
        GUILayout.BeginHorizontal();
        for (int i = 0; i < GameSettings.Resolutions.Length; i++)
        {
            var r = GameSettings.Resolutions[i];
            bool on = GameSettings.ResolutionIndex == i;
            GUI.color = on ? new Color(1f, 0.9f, 0.5f) : Color.white;
            if (GUILayout.Button(r.x + "×" + r.y, on ? sBtnOn : sBtnC, GUILayout.Height(30)))
            {
                GameSettings.ResolutionIndex = i;
                GameSettings.Save();
                GameSettings.ApplyResolution();
            }
            GUI.color = Color.white;
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(10);
        if (ToggleRow("全屏显示", GameSettings.Fullscreen))
        {
            GameSettings.Fullscreen = !GameSettings.Fullscreen;
            GameSettings.Save();
            GameSettings.ApplyResolution();
        }

        GUILayout.Space(10);
        GUILayout.Label("镜头移动速度", sSmall);
        GUILayout.BeginHorizontal();
        string[] speedNames = { "慢", "标准", "快" };
        float[] speedValues = { 0.7f, 1f, 1.5f };
        for (int i = 0; i < 3; i++)
        {
            bool on = Mathf.Abs(GameSettings.CameraSpeed - speedValues[i]) < 0.01f;
            GUI.color = on ? new Color(1f, 0.9f, 0.5f) : Color.white;
            if (GUILayout.Button(speedNames[i], on ? sBtnOn : sBtnC, GUILayout.Height(30)))
            {
                GameSettings.CameraSpeed = speedValues[i];
                GameSettings.Save();
            }
            GUI.color = Color.white;
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(10);
        if (ToggleRow("显示网格", GameSettings.ShowGrid))
        {
            GameSettings.ShowGrid = !GameSettings.ShowGrid;
            GameSettings.Save();
            GameSettings.ApplyExtras();
        }
        if (ToggleRow("显示血条", GameSettings.ShowHealthBars))
        {
            GameSettings.ShowHealthBars = !GameSettings.ShowHealthBars;
            GameSettings.Save();
        }
        if (ToggleRow("打击粒子", GameSettings.Particles))
        {
            GameSettings.Particles = !GameSettings.Particles;
            GameSettings.Save();
        }
        if (ToggleRow("像素风画面", GameSettings.Pixelation))
        {
            GameSettings.Pixelation = !GameSettings.Pixelation;
            GameSettings.Save();
            GameSettings.ApplyExtras();
        }
        if (ToggleRow("音　效", GameSettings.Sfx))
        {
            GameSettings.Sfx = !GameSettings.Sfx;
            GameSettings.Save();
            GameSettings.ApplyAudio();
            GameAudio.Click();
        }
        if (ToggleRow("环境风声", GameSettings.Ambient))
        {
            GameSettings.Ambient = !GameSettings.Ambient;
            GameSettings.Save();
            GameSettings.ApplyAudio();
        }

        GUILayout.FlexibleSpace();
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("恢复默认", sBtnC, GUILayout.Height(34))) GameSettings.ResetToDefault();
        if (GUILayout.Button("关　闭", sBtnC, GUILayout.Height(34))) settingsOpen = false;
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }

    bool ToggleRow(string label, bool value)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, sSmall, GUILayout.Width(160));
        bool clicked = GUILayout.Button(value ? "开" : "关", sBtnC, GUILayout.Width(70), GUILayout.Height(28));
        GUILayout.EndHorizontal();
        return clicked;
    }
}
