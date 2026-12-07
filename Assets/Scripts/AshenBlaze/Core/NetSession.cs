using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

/* =====================================================================
 *  局域网对战（1v1）
 *  主机权威：主机跑全部模拟；客户端只发指令、收快照，画面按快照插值。
 *  纯 TCP + 自定义二进制协议，不依赖任何第三方网络库。
 * ===================================================================== */

public enum NetRole { None = 0, Host = 1, Client = 2 }

public enum NetPhase { Idle = 0, Listening = 1, Connecting = 2, Lobby = 3, Playing = 4 }

public class NetSession : MonoBehaviour
{
    public static NetSession I { get; private set; }

    public const int Port = 7777;
    const float SnapshotInterval = 0.1f;

    // 消息类型
    const byte MsgStart = 2;      // 主机 → 客户端：开局
    const byte MsgRequest = 3;    // 客户端 → 主机：指令
    const byte MsgSnapshot = 4;   // 主机 → 客户端：状态快照
    const byte MsgResult = 5;     // 主机 → 客户端：胜负
    const byte MsgBye = 6;
    // 本地事件（不进网络）
    const byte EvConnected = 250;
    const byte EvLost = 251;

    // 指令子类型
    const byte ReqBuild = 1, ReqDemolish = 2, ReqUpgrade = 3, ReqTrain = 4, ReqCancelTrain = 5, ReqMove = 6, ReqAttack = 7;

    public NetRole role = NetRole.None;
    public NetPhase phase = NetPhase.Idle;
    public string statusText = "";
    public float ping = 0f;

    public static bool Active => I != null && I.role != NetRole.None;
    public static bool IsClient => I != null && I.role == NetRole.Client && I.phase == NetPhase.Playing;
    public static bool IsHost => I != null && I.role == NetRole.Host && I.phase == NetPhase.Playing;

    /// <summary>本地玩家属于哪个阵营（主机蓝方 1，客户端红方 2）</summary>
    public static int MyTeam => (I != null && I.role == NetRole.Client) ? Defs.EnemyTeam : Defs.PlayerTeam;
    public static int OpTeam => MyTeam == Defs.PlayerTeam ? Defs.EnemyTeam : Defs.PlayerTeam;

    // ---------------------------------------------------------------- 网络
    TcpListener listener;
    TcpClient socket;
    NetworkStream stream;
    Thread ioThread;
    volatile bool running;
    readonly object sendLock = new object();
    readonly Queue<byte[]> inbox = new Queue<byte[]>();
    readonly object inboxLock = new object();
    float snapTimer;
    float pingTimer;
    bool lostReported;

    // 客户端镜像
    readonly Dictionary<int, PlacedBuilding> netBuildings = new Dictionary<int, PlacedBuilding>();
    readonly Dictionary<int, Unit> netUnits = new Dictionary<int, Unit>();
    readonly List<int> seenBuildings = new List<int>();
    readonly List<int> seenUnits = new List<int>();
    readonly List<int> scratch = new List<int>();
    readonly List<Unit> aliveUnits = new List<Unit>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (I != null) return;
        var go = new GameObject("NetSession");
        DontDestroyOnLoad(go);
        go.AddComponent<NetSession>();
    }

    void Awake()
    {
        if (I != null && I != this) { Destroy(gameObject); return; }
        I = this;
        Application.runInBackground = true;
    }

    void OnDestroy()
    {
        if (I == this) Shutdown();
    }

    // ---------------------------------------------------------------- 建房 / 加入

    public void StartHost()
    {
        Shutdown();
        role = NetRole.Host;
        phase = NetPhase.Listening;
        statusText = "等待对手连接…";
        lostReported = false;
        try
        {
            listener = new TcpListener(IPAddress.Any, Port);
            listener.Start();
        }
        catch (Exception)
        {
            Fail("端口 " + Port + " 被占用，关掉占用它的程序再试");
            return;
        }

        running = true;
        ioThread = new Thread(AcceptLoop) { IsBackground = true };
        ioThread.Start();
    }

    public void Join(string ip)
    {
        Shutdown();
        role = NetRole.Client;
        phase = NetPhase.Connecting;
        statusText = "正在连接 " + ip + " …";
        lostReported = false;
        running = true;

        ioThread = new Thread(() => ConnectLoop(ip)) { IsBackground = true };
        ioThread.Start();
    }

    void AcceptLoop()
    {
        try
        {
            var c = listener.AcceptTcpClient();
            c.NoDelay = true;
            socket = c;
            stream = c.GetStream();
            Enqueue(new byte[] { EvConnected });
            ReadLoop();
        }
        catch (Exception)
        {
            if (running) Enqueue(new byte[] { EvLost });
        }
    }

    void ConnectLoop(string ip)
    {
        try
        {
            var c = new TcpClient();
            c.NoDelay = true;
            var ar = c.BeginConnect(ip, Port, null, null);
            if (!ar.AsyncWaitHandle.WaitOne(5000))
            {
                c.Close();
                Enqueue(new byte[] { EvLost });
                return;
            }
            c.EndConnect(ar);
            socket = c;
            stream = c.GetStream();
            Enqueue(new byte[] { EvConnected });
            ReadLoop();
        }
        catch (Exception)
        {
            Enqueue(new byte[] { EvLost });
        }
    }

    void ReadLoop()
    {
        var head = new byte[4];
        try
        {
            while (running)
            {
                if (!ReadExact(head, 4)) break;
                int len = BitConverter.ToInt32(head, 0);
                if (len <= 0 || len > 512 * 1024) break;
                var buf = new byte[len];
                if (!ReadExact(buf, len)) break;
                Enqueue(buf);
            }
        }
        catch (Exception) { }

        if (running) Enqueue(new byte[] { EvLost });
    }

    bool ReadExact(byte[] buf, int count)
    {
        int got = 0;
        while (got < count)
        {
            int n = stream.Read(buf, got, count - got);
            if (n <= 0) return false;
            got += n;
        }
        return true;
    }

    void Enqueue(byte[] msg)
    {
        lock (inboxLock) inbox.Enqueue(msg);
    }

    void Fail(string reason)
    {
        statusText = reason;
        phase = NetPhase.Idle;
        role = NetRole.None;
        Shutdown();
    }

    public void Shutdown()
    {
        running = false;
        try { if (stream != null) stream.Close(); } catch (Exception) { }
        try { if (socket != null) socket.Close(); } catch (Exception) { }
        try { if (listener != null) listener.Stop(); } catch (Exception) { }
        stream = null;
        socket = null;
        listener = null;
    }

    /// <summary>主动退出对战（回主菜单）</summary>
    public void Leave()
    {
        if (phase == NetPhase.Playing || phase == NetPhase.Lobby) Send(MsgBye, null);
        Shutdown();
        role = NetRole.None;
        phase = NetPhase.Idle;
        statusText = "";
        netBuildings.Clear();
        netUnits.Clear();
    }

    public void CancelLobby()
    {
        Leave();
    }

    /// <summary>重开一局时清掉客户端镜像，避免复用已经销毁的建筑/单位引用</summary>
    public void ClearMirrors()
    {
        netBuildings.Clear();
        netUnits.Clear();
        seenBuildings.Clear();
        seenUnits.Clear();
    }

    static string cachedIps;

    public static string LocalAddresses()
    {
        if (!string.IsNullOrEmpty(cachedIps)) return cachedIps;
        try
        {
            var ips = Dns.GetHostAddresses(Dns.GetHostName());
            string s = "";
            for (int i = 0; i < ips.Length; i++)
            {
                if (ips[i].AddressFamily != AddressFamily.InterNetwork) continue;
                string a = ips[i].ToString();
                if (a.StartsWith("127.")) continue;
                s += (s == "" ? "" : "　/　") + a;
            }
            cachedIps = s == "" ? "（未找到局域网 IP）" : s;
        }
        catch (Exception)
        {
            cachedIps = "（未找到局域网 IP）";
        }
        return cachedIps;
    }

    // ---------------------------------------------------------------- 主循环

    void Update()
    {
        if (phase == NetPhase.Idle) return;

        ProcessInbox();

        if (IsHost && GameManager.I != null && GameManager.I.State == GameState.Playing)
        {
            snapTimer += Time.unscaledDeltaTime;
            if (snapTimer >= SnapshotInterval)
            {
                snapTimer = 0f;
                SendSnapshot();
            }
        }
    }

    void ProcessInbox()
    {
        while (true)
        {
            byte[] msg = null;
            lock (inboxLock)
            {
                if (inbox.Count == 0) break;
                msg = inbox.Dequeue();
            }
            if (msg == null || msg.Length == 0) continue;

            byte type = msg[0];
            if (type == EvConnected) { OnConnected(); continue; }
            if (type == EvLost) { OnLost(); continue; }

            try
            {
                using (var r = new BinaryReader(new MemoryStream(msg, 1, msg.Length - 1)))
                {
                    switch (type)
                    {
                        case MsgStart: OnStart(r); break;
                        case MsgRequest: if (role == NetRole.Host) HandleRequest(r); break;
                        case MsgSnapshot: if (role == NetRole.Client) ApplySnapshot(r); break;
                        case MsgResult: OnResult(r); break;
                        case MsgBye: OnLost(); break;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("局域网消息解析失败: " + e.Message);
            }
        }
    }

    void OnConnected()
    {
        lostReported = false;
        phase = NetPhase.Lobby;
        statusText = role == NetRole.Host ? "对手已连接" : "已连接，等待主机开始";
    }

    void OnLost()
    {
        if (lostReported) return;
        lostReported = true;

        bool wasPlaying = phase == NetPhase.Playing;
        Shutdown();
        phase = NetPhase.Idle;

        if (wasPlaying && GameManager.I != null)
        {
            statusText = "连接已断开";
            GameManager.I.BackToMenu();
            if (HUD.I != null) HUD.I.ReturnToNetPage("与对手的连接已断开，对局中止");
        }
        else
        {
            statusText = role == NetRole.Host ? "连接失败：对手未连上" : "连接失败：检查 IP、端口与防火墙";
        }
        role = NetRole.None;
    }

    // ---------------------------------------------------------------- 开局

    public void StartBattleAsHost()
    {
        if (role != NetRole.Host) return;
        Send(MsgStart, w =>
        {
            w.Write((byte)Defs.EnemyTeam);   // 客户端阵营
            w.Write((byte)0);                // 保留
        });
        phase = NetPhase.Playing;
        statusText = "";
        GameManager.I.StartNetBattle(true);
    }

    void OnStart(BinaryReader r)
    {
        phase = NetPhase.Playing;
        statusText = "";
        GameManager.I.StartNetBattle(false);
    }

    // ---------------------------------------------------------------- 发送

    void Send(byte type, Action<BinaryWriter> body)
    {
        if (stream == null) return;

        byte[] payload;
        using (var ms = new MemoryStream())
        {
            using (var w = new BinaryWriter(ms))
            {
                w.Write(type);
                if (body != null) body(w);
            }
            payload = ms.ToArray();
        }

        try
        {
            lock (sendLock)
            {
                var head = BitConverter.GetBytes(payload.Length);
                stream.Write(head, 0, 4);
                stream.Write(payload, 0, payload.Length);
                stream.Flush();
            }
        }
        catch (Exception)
        {
            Enqueue(new byte[] { EvLost });
        }
    }

    // ---------------------------------------------------------------- 快照（主机）

    void SendSnapshot()
    {
        var reg = Registry.I;
        var gm = GameManager.I;
        if (reg == null || gm == null) return;

        aliveUnits.Clear();
        for (int i = 0; i < Unit.All.Count; i++)
        {
            var u = Unit.All[i];
            if (u != null && u.IsAlive) aliveUnits.Add(u);
        }

        Send(MsgSnapshot, w =>
        {
            w.Write(gm.PlayTime);
            for (int t = 1; t <= 2; t++)
                for (int k = 0; k < 4; k++)
                    w.Write(Economy.I != null ? Economy.I.Get(t, (ResKind)k) : 0);

            var bs = reg.All;
            w.Write((short)bs.Count);
            for (int i = 0; i < bs.Count; i++)
            {
                var b = bs[i];
                if (!b.IsAlive) { w.Write(-1); continue; }
                w.Write(b.id);
                w.Write((byte)b.kind);
                w.Write((byte)b.team);
                w.Write((short)b.min.x);
                w.Write((short)b.min.y);
                w.Write((byte)b.level);
                w.Write(b.hp);
                w.Write(b.maxHp);
                var rt = b.rt;
                int qc = rt != null ? rt.queue.Count : 0;
                w.Write((byte)qc);
                for (int q = 0; q < qc; q++) w.Write((byte)rt.queue[q]);
            }

            w.Write((short)aliveUnits.Count);
            for (int i = 0; i < aliveUnits.Count; i++)
            {
                var u = aliveUnits[i];
                w.Write(u.id);
                w.Write((byte)u.kind);
                w.Write((byte)u.team);
                w.Write((byte)u.tier);
                w.Write(u.Center.x);
                w.Write(u.Center.y);
                w.Write(u.hp);
                w.Write(u.maxHp);
            }
        });
    }

    // ---------------------------------------------------------------- 快照应用（客户端）

    void ApplySnapshot(BinaryReader r)
    {
        var gm = GameManager.I;
        if (gm == null || gm.State != GameState.Playing) return;

        gm.NetClock = r.ReadSingle();

        var eco = Economy.I;
        if (eco != null)
            for (int t = 1; t <= 2; t++)
                for (int k = 0; k < 4; k++)
                    eco.Set(t, (ResKind)k, r.ReadInt32());

        int bCount = r.ReadInt16();
        seenBuildings.Clear();
        for (int i = 0; i < bCount; i++)
        {
            int id = r.ReadInt32();
            if (id < 0) continue;
            var kind = (BuildingKind)r.ReadByte();
            int team = r.ReadByte();
            int bx = r.ReadInt16();
            int by = r.ReadInt16();
            int level = r.ReadByte();
            int hp = r.ReadInt32();
            int maxHp = r.ReadInt32();
            int qc = r.ReadByte();
            var queue = new UnitKind[qc];
            for (int q = 0; q < qc; q++) queue[q] = (UnitKind)r.ReadByte();

            seenBuildings.Add(id);

            PlacedBuilding b;
            if (!netBuildings.TryGetValue(id, out b) || b == null)
            {
                b = RemoteCreateBuilding(id, kind, team, new Vector2Int(bx, by), level, hp, maxHp);
                if (b == null) continue;
                netBuildings[id] = b;
            }
            else if (b.level != level)
            {
                b.level = level;
                if (b.rt != null) b.rt.OnUpgraded();
            }

            b.hp = hp;
            b.maxHp = maxHp;

            if (b.rt != null)
            {
                b.rt.remote = true;
                b.rt.queue.Clear();
                for (int q = 0; q < qc; q++) b.rt.queue.Add(queue[q]);
            }
        }

        // 移除主机那边已经没有的建筑
        if (seenBuildings.Count != netBuildings.Count)
        {
            scratch.Clear();
            foreach (var kv in netBuildings)
                if (!seenBuildings.Contains(kv.Key)) scratch.Add(kv.Key);
            for (int i = 0; i < scratch.Count; i++)
            {
                PlacedBuilding b;
                if (netBuildings.TryGetValue(scratch[i], out b) && b != null)
                    Registry.I.Remove(b);
                netBuildings.Remove(scratch[i]);
            }
        }

        int uCount = r.ReadInt16();
        seenUnits.Clear();
        for (int i = 0; i < uCount; i++)
        {
            int id = r.ReadInt32();
            var kind = (UnitKind)r.ReadByte();
            int team = r.ReadByte();
            int tier = r.ReadByte();
            float x = r.ReadSingle();
            float y = r.ReadSingle();
            int hp = r.ReadInt32();
            int maxHp = r.ReadInt32();

            seenUnits.Add(id);

            Unit u;
            if (!netUnits.TryGetValue(id, out u) || u == null)
            {
                u = Unit.CreateRemote(id, team, kind, tier, new Vector3(x, y, 0f));
                if (u == null) continue;
                netUnits[id] = u;
            }
            u.hp = hp;
            u.maxHp = maxHp;
            u.SetNetTarget(new Vector3(x, y, 0f));
        }

        if (seenUnits.Count != netUnits.Count)
        {
            scratch.Clear();
            foreach (var kv in netUnits)
                if (!seenUnits.Contains(kv.Key)) scratch.Add(kv.Key);
            for (int i = 0; i < scratch.Count; i++)
            {
                Unit u;
                if (netUnits.TryGetValue(scratch[i], out u) && u != null)
                {
                    if (SelectionManager.I != null) SelectionManager.I.Forget(u);
                    u.hp = 0;
                    Destroy(u.gameObject);
                }
                netUnits.Remove(scratch[i]);
            }
        }
    }

    PlacedBuilding RemoteCreateBuilding(int id, BuildingKind kind, int team, Vector2Int min, int level, int hp, int maxHp)
    {
        var b = BuildingFactory.PlaceRemote(id, kind, team, min, level);
        if (b == null) return null;
        b.hp = hp;
        b.maxHp = maxHp;
        return b;
    }

    // ---------------------------------------------------------------- 指令（客户端 → 主机）

    public void SendBuild(BuildingKind kind, Vector2Int min)
    {
        Send(MsgRequest, w =>
        {
            w.Write(ReqBuild);
            w.Write((byte)kind);
            w.Write((short)min.x);
            w.Write((short)min.y);
        });
    }

    public void SendDemolish(int buildingId)
    {
        Send(MsgRequest, w => { w.Write(ReqDemolish); w.Write(buildingId); });
    }

    public void SendUpgrade(int buildingId)
    {
        Send(MsgRequest, w => { w.Write(ReqUpgrade); w.Write(buildingId); });
    }

    public void SendTrain(int buildingId, UnitKind k)
    {
        Send(MsgRequest, w => { w.Write(ReqTrain); w.Write(buildingId); w.Write((byte)k); });
    }

    public void SendCancelTrain(int buildingId, int index)
    {
        Send(MsgRequest, w => { w.Write(ReqCancelTrain); w.Write(buildingId); w.Write((byte)Mathf.Clamp(index, 0, 255)); });
    }

    public void SendMove(List<int> unitIds, Vector3 target)
    {
        if (unitIds == null || unitIds.Count == 0) return;
        Send(MsgRequest, w =>
        {
            w.Write(ReqMove);
            w.Write((byte)Mathf.Min(unitIds.Count, 200));
            for (int i = 0; i < unitIds.Count && i < 200; i++) w.Write(unitIds[i]);
            w.Write(target.x);
            w.Write(target.y);
        });
    }

    public void SendAttack(List<int> unitIds, bool targetIsUnit, int targetId)
    {
        if (unitIds == null || unitIds.Count == 0) return;
        Send(MsgRequest, w =>
        {
            w.Write(ReqAttack);
            w.Write((byte)Mathf.Min(unitIds.Count, 200));
            for (int i = 0; i < unitIds.Count && i < 200; i++) w.Write(unitIds[i]);
            w.Write((byte)(targetIsUnit ? 0 : 1));
            w.Write(targetId);
        });
    }

    // ---------------------------------------------------------------- 指令处理（主机）

    void HandleRequest(BinaryReader r)
    {
        if (GameManager.I == null || GameManager.I.State != GameState.Playing) return;

        int guest = Defs.EnemyTeam;
        byte sub = r.ReadByte();

        switch (sub)
        {
            case ReqBuild:
                {
                    var kind = (BuildingKind)r.ReadByte();
                    int x = r.ReadInt16(), y = r.ReadInt16();
                    var def = Defs.B(kind);
                    if (def == null) return;
                    string reason;
                    if (!BuildingFactory.CanPlace(kind, guest, new Vector2Int(x, y), out reason)) return;
                    if (!Economy.I.Spend(guest, def.cost)) return;
                    BuildingFactory.Place(kind, guest, new Vector2Int(x, y));
                    break;
                }
            case ReqDemolish:
                {
                    var b = Registry.I.Get(r.ReadInt32());
                    if (b == null || !b.IsAlive || b.team != guest) return;
                    if (b.kind == BuildingKind.Headquarters) return;
                    Economy.I.Refund(b.team, b.Def.cost, 0.5f);
                    Registry.I.Remove(b);
                    break;
                }
            case ReqUpgrade:
                {
                    var b = Registry.I.Get(r.ReadInt32());
                    if (b == null || !b.IsAlive || b.team != guest) return;
                    if (BuildingPlacer.I != null) BuildingPlacer.I.Upgrade(b);
                    break;
                }
            case ReqTrain:
                {
                    var b = Registry.I.Get(r.ReadInt32());
                    var k = (UnitKind)r.ReadByte();
                    if (b == null || !b.IsAlive || b.team != guest || b.rt == null) return;
                    b.rt.Enqueue(k);
                    break;
                }
            case ReqCancelTrain:
                {
                    var b = Registry.I.Get(r.ReadInt32());
                    int idx = r.ReadByte();
                    if (b == null || !b.IsAlive || b.team != guest || b.rt == null) return;
                    b.rt.CancelQueue(idx);
                    break;
                }
            case ReqMove:
                {
                    int n = r.ReadByte();
                    var ids = new int[n];
                    for (int i = 0; i < n; i++) ids[i] = r.ReadInt32();
                    float x = r.ReadSingle(), y = r.ReadSingle();
                    var dest = new Vector3(x, y, GridMap.I != null ? GridMap.I.PlaneZ : 0f);
                    for (int i = 0; i < n; i++)
                    {
                        var u = UnitById(ids[i]);
                        if (u != null && u.IsAlive && u.team == guest) u.CommandMove(dest);
                    }
                    break;
                }
            case ReqAttack:
                {
                    int n = r.ReadByte();
                    var ids = new int[n];
                    for (int i = 0; i < n; i++) ids[i] = r.ReadInt32();
                    bool targetIsUnit = r.ReadByte() == 0;
                    int targetId = r.ReadInt32();

                    if (targetIsUnit)
                    {
                        var tu = UnitById(targetId);
                        if (tu == null || !tu.IsAlive || tu.team == guest) return;
                        for (int i = 0; i < n; i++)
                        {
                            var u = UnitById(ids[i]);
                            if (u != null && u.IsAlive && u.team == guest) u.CommandAttack(tu);
                        }
                    }
                    else
                    {
                        var tb = Registry.I.Get(targetId);
                        if (tb == null || !tb.IsAlive || tb.team == guest) return;
                        for (int i = 0; i < n; i++)
                        {
                            var u = UnitById(ids[i]);
                            if (u != null && u.IsAlive && u.team == guest) u.CommandAttack(tb);
                        }
                    }
                    break;
                }
        }
    }

    // ---------------------------------------------------------------- 胜负

    public void SendResult(int winnerTeam)
    {
        Send(MsgResult, w => w.Write((byte)winnerTeam));
    }

    void OnResult(BinaryReader r)
    {
        int winner = r.ReadByte();
        if (GameManager.I != null) GameManager.I.SetNetResult(winner == MyTeam);
    }

    // ---------------------------------------------------------------- 工具

    public static Unit UnitById(int id)
    {
        for (int i = 0; i < Unit.All.Count; i++)
            if (Unit.All[i] != null && Unit.All[i].id == id) return Unit.All[i];
        return null;
    }

    /// <summary>当前选中单位的 id 列表（发给主机用）</summary>
    public static void CollectIds(List<Unit> units, List<int> output)
    {
        output.Clear();
        if (units == null) return;
        for (int i = 0; i < units.Count; i++)
            if (units[i] != null && units[i].IsAlive) output.Add(units[i].id);
    }
}
