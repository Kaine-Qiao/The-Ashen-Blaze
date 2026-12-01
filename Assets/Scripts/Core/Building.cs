using System.Collections.Generic;
using UnityEngine;

public class Building : Entity
{
    public BuildingDef Def;
    public int Level = 1;
    public int CellX, CellY;
    public bool Damaged;

    // 兵种塔经验
    public int ExpLevel = 1;
    public float Exp;

    float yTimer;
    float spawnTimer;
    float atkTimer;
    float flash;
    float foodWarnTimer;

    SpriteRenderer body;
    SpriteRenderer glyph;
    SpriteRenderer selectRing;
    TextMesh label;
    TextMesh subLabel;
    Color bodyBase;

    public float WorldW { get { return Def.SizeX * GameDB.CellSize; } }
    public float WorldH { get { return Def.SizeY * GameDB.CellSize; } }

    public static Building Spawn(BuildingDef def, Faction f, int cx, int cy, int level)
    {
        var go = new GameObject(def.Name);
        var b = go.AddComponent<Building>();
        b.Init(def, f, cx, cy, level);
        return b;
    }

    void Init(BuildingDef def, Faction f, int cx, int cy, int level)
    {
        Def = def;
        Faction = f;
        Level = level;
        CellX = cx; CellY = cy;

        var state = BattleManager.I.State(f);
        if (def.IsBase)
            MaxHp = def.Hp * (1f + 0.2f * (level - 1));
        else
            MaxHp = def.Hp;
        Hp = MaxHp;
        IsAlive = true;

        transform.position = GameDB.RectCenter(cx, cy, def.SizeX, def.SizeY);
        int order = GameDB.SortOrder(transform.position);

        float w = WorldW - 0.06f;
        float h = WorldH - 0.06f;
        bodyBase = GameDB.FactionDark(f);

        // 外描边
        var outline = NewSR("outline", ShapeFactory.Square, GameDB.FactionColor(f) * new Color(1f, 1f, 1f, 0.85f), order - 1);
        outline.transform.localScale = new Vector3(w + 0.06f, h + 0.06f, 1f);

        body = NewSR("body", ShapeFactory.Square, bodyBase, order);
        body.transform.localScale = new Vector3(w, h, 1f);

        glyph = NewSR("glyph", GameDB.ShapeSprite(def.Sprite), def.Tint, order + 1);
        float g = Mathf.Min(w, h) * (def.IsBase ? 0.62f : 0.5f);
        glyph.transform.localScale = new Vector3(g, g, 1f);

        if (def.IsBase)
        {
            var ring = NewSR("ring", ShapeFactory.Ring, new Color(GameDB.FactionColor(f).r, GameDB.FactionColor(f).g, GameDB.FactionColor(f).b, 0.75f), order + 2);
            ring.transform.localScale = new Vector3(w * 0.95f, h * 0.95f, 1f);
            glyph.gameObject.SetActive(false);
        }

        // 选中环
        selectRing = NewSR("select", ShapeFactory.Frame, new Color(1f, 1f, 1f, 0.95f), order + 3);
        selectRing.transform.localScale = new Vector3(w + 0.12f, h + 0.12f, 1f);
        selectRing.gameObject.SetActive(false);

        // 标签
        label = NewText("label", def.Short, new Color(1f, 1f, 1f, 0.94f), 42, order + 4);
        label.transform.localPosition = new Vector3(0f, -h * 0.5f + 0.06f, 0f);
        subLabel = NewText("sub", "", GameDB.TextDim, 30, order + 4);
        subLabel.transform.localPosition = new Vector3(0f, h * 0.5f + 0.16f, 0f);

        // 碰撞体（阻挡小兵）
        var col = gameObject.AddComponent<BoxCollider2D>();
        col.size = new Vector3(WorldW, WorldH, 1f);

        Bar = WorldBar.Create(transform, WorldW * 0.9f, h * 0.5f + 0.26f,
            GameDB.FactionColor(f), 1f);

        // 计时错开
        yTimer = Random.Range(0f, 0.5f);
        spawnTimer = Random.Range(0f, 0.5f);
        atkTimer = Random.Range(0f, 0.3f);

        UpdateLevelLabel();
    }

    SpriteRenderer NewSR(string name, Sprite sprite, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    TextMesh NewText(string name, string text, Color color, int size, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.font = UIFactory.UiFont;
        tm.fontSize = size;
        tm.characterSize = 0.012f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;
        var mr = go.GetComponent<MeshRenderer>();
        if (UIFactory.UiFont != null) mr.sharedMaterial = UIFactory.UiFont.material;
        mr.sortingOrder = order;
        return tm;
    }

    void Update()
    {
        if (flash > 0f)
        {
            flash = Mathf.Max(0f, flash - Time.deltaTime * 7f);
            if (body != null) body.color = Color.Lerp(bodyBase, Color.white, flash);
        }
        if (foodWarnTimer > 0f) foodWarnTimer -= Time.deltaTime;

        if (!IsAlive || !BattleManager.I.Running) return;
        float dt = Time.deltaTime;

        switch (Def.Category)
        {
            case TowerCategory.Resource: TickResource(dt); break;
            case TowerCategory.Barracks: TickBarracks(dt); break;
            case TowerCategory.Defense: TickDefense(dt); break;
            case TowerCategory.Culture: TickCulture(dt); break;
        }
    }

    // ---------- 资源塔 ----------
    public float YieldIntervalNow
    {
        get { return Def.YieldInterval * (1f - 0.05f * (Level - 1)); }
    }

    public int YieldAmount(ResourceType t)
    {
        float k = (1f + 0.2f * (Level - 1)) * BattleManager.I.State(Faction).ResourceMult;
        return Mathf.RoundToInt(Def.Yield[(int)t] * k);
    }

    void TickResource(float dt)
    {
        yTimer += dt;
        if (yTimer < YieldIntervalNow) return;
        yTimer = 0f;
        var st = BattleManager.I.State(Faction);
        for (int i = 0; i < 4; i++)
        {
            int a = YieldAmount((ResourceType)i);
            if (a > 0) st.Add((ResourceType)i, a);
        }
    }

    // ---------- 兵种塔 ----------
    public float SpawnIntervalNow
    {
        get
        {
            float speed = BattleManager.I.State(Faction).AttackSpeedMult;
            return Def.SpawnInterval * (1f - 0.1f * (Level - 1)) / speed;
        }
    }

    public int SpawnCountNow { get { return Def.SpawnCount + (Level - 1); } }

    void TickBarracks(float dt)
    {
        spawnTimer += dt;
        if (spawnTimer < SpawnIntervalNow) return;
        spawnTimer = 0f;

        var st = BattleManager.I.State(Faction);
        int count = SpawnCountNow;
        int foodCost = GameDB.Unit(Def.Unit).Food * count;
        if (st.Food < foodCost)
        {
            if (Faction == Faction.Player && foodWarnTimer <= 0f)
            {
                foodWarnTimer = 5f;
                if (BattleManager.I.Hud != null) BattleManager.I.Hud.Toast("干粮不足，出兵暂停");
            }
            return; // 干粮不足，跳过本轮
        }
        if (!BattleManager.I.CanSpawnUnit(Faction)) return;

        st.Food -= foodCost;
        float dir = Faction == Faction.Player ? 1f : -1f;
        Vector3 basePos = transform.position + new Vector3(dir * (WorldW * 0.5f + 0.25f), 0f, 0f);
        int level = ExpLevel;
        for (int i = 0; i < count; i++)
        {
            Vector3 p = basePos + new Vector3(Random.Range(-0.12f, 0.12f), Random.Range(-0.3f, 0.3f), 0f);
            BattleManager.I.SpawnUnit(Def.Unit, Faction, p, level, this);
        }
        AudioManager.Play("spawn", 0.35f);
    }

    public void AddExp(float amount)
    {
        if (ExpLevel >= 10) return;
        Exp += amount;
        while (ExpLevel < 10 && Exp >= NeedExp(ExpLevel))
        {
            Exp -= NeedExp(ExpLevel);
            ExpLevel++;
            UpdateLevelLabel();
        }
    }

    float NeedExp(int lvl) { return 40f + 30f * (lvl - 1); }

    // ---------- 防御塔 ----------
    public float RangeNow
    {
        get
        {
            float baseRange = Def.Range;
            return baseRange * (1f + 0.05f * (Level - 1));
        }
    }

    float AttackIntervalNow
    {
        get
        {
            float speed = BattleManager.I.State(Faction).AttackSpeedMult;
            float lvlK = Def.Category == TowerCategory.Culture ? 1f + 0.1f * (Level - 1) : 1f + 0.1f * (Level - 1);
            return Def.AttackInterval / lvlK / speed;
        }
    }

    float DamageNow
    {
        get { return Def.Damage * (1f + 0.2f * (Level - 1)) * BattleManager.I.State(Faction).AttackMult; }
    }

    void TickDefense(float dt)
    {
        atkTimer += dt;
        if (atkTimer < AttackIntervalNow) return;

        Entity target = BattleManager.I.NearestEnemyUnit(transform.position, RangeNow, Faction);
        if (target == null) return;

        atkTimer = 0f;
        FireAt(target, DamageNow);
    }

    void TickCulture(float dt)
    {
        atkTimer += dt;
        if (atkTimer < AttackIntervalNow) return;

        var targets = BattleManager.I.NearestEnemyUnits(transform.position, RangeNow, Faction, Def.MaxTargets);
        if (targets.Count == 0) return;

        atkTimer = 0f;
        Color c = Def.Tint;
        for (int i = 0; i < targets.Count; i++)
            Projectile.Fire(transform.position, targets[i], DamageNow, Faction, false, 0f, 0f, c, 12f);
        AudioManager.Play("hit", 0.18f);
    }

    void FireAt(Entity target, float damage)
    {
        if (Def.IsCannon)
        {
            Projectile.Fire(transform.position, target, damage, Faction, true, Def.SplashRadius, Def.SplashFrac, Def.Tint, 8f);
            AudioManager.Play("boom", 0.25f);
        }
        else
        {
            Projectile.Fire(transform.position, target, damage, Faction, false, 0f, 0f, Def.Tint, 12f);
            AudioManager.Play("shoot", 0.12f);
        }
    }

    // ---------- 伤害 ----------
    public override void TakeDamage(float amount, Faction from, Vector3 hitDir)
    {
        if (!IsAlive) return;
        float applied = amount * BattleManager.I.State(Faction).DamageTakenMult;
        Hp -= applied;
        Damaged = true;
        flash = 1f;
        ShowBar();
        RefreshBar();
        if (FxManager.Instance != null)
            FxManager.Instance.DamageText(AimPoint + new Vector3(0f, WorldH * 0.5f + 0.25f, 0f),
                Mathf.Max(1, Mathf.RoundToInt(applied)).ToString(), GameDB.ColGold, 18);

        if (Def.IsBase) BattleManager.I.NotifyBaseAttacked(Faction);
        if (Hp <= 0f) Die();
    }

    void Die()
    {
        IsAlive = false;
        Hp = 0f;
        if (Bar != null) Bar.SetVisible(false);
        BattleManager.I.UnregisterBuilding(this);
        BattleManager.I.Grid.SetBlocked(CellX, CellY, Def.SizeX, Def.SizeY, false);

        if (FxManager.Instance != null)
        {
            FxManager.Instance.Explosion(transform.position, GameDB.FactionColor(Faction), Mathf.Max(WorldW, WorldH) * 0.8f);
        }
        AudioManager.Play("demolish", 0.5f);

        if (Def.IsBase)
        {
            BattleManager.I.OnBaseDestroyed(this);
            gameObject.SetActive(false);
            Destroy(gameObject, 0.2f);
        }
        else
        {
            if (Faction == Faction.Player && BattleManager.I.Hud != null)
                BattleManager.I.Hud.Toast(Def.Name + " 被摧毁");
            Destroy(gameObject);
        }
    }

    // ---------- 升级 / 拆除 ----------
    public int MaxLevel { get { return Def.IsBase ? GameDB.MaxBaseLevel : GameDB.MaxTowerLevel; } }

    public Cost UpgradeCost
    {
        get
        {
            int next = Level + 1;
            if (Def.IsBase) return new Cost(200 * next, 100 * next, 80 * next);
            return new Cost(50 * next, 30 * next, 20 * next);
        }
    }

    public bool CanUpgrade(out string reason)
    {
        reason = null;
        if (Level >= MaxLevel) { reason = "已满级"; return false; }
        if (!Def.IsBase)
        {
            var baseB = BattleManager.I.BaseOf(Faction);
            if (baseB != null && Level + 1 > baseB.Level)
            {
                reason = "需要大本营等级 " + (Level + 1);
                return false;
            }
        }
        if (!BattleManager.I.State(Faction).CanAfford(UpgradeCost)) { reason = "资源不足"; return false; }
        return true;
    }

    public void ApplyUpgrade()
    {
        float ratio = MaxHp > 0f ? Hp / MaxHp : 1f;
        Level++;
        if (Def.IsBase)
        {
            float baseHp = Def.Hp;
            MaxHp = baseHp * (1f + 0.2f * (Level - 1));
            Hp = MaxHp * ratio;
            RefreshBar();
        }
        UpdateLevelLabel();
        AudioManager.Play("upgrade", 0.5f);
    }

    public Cost SellRefund
    {
        get { return Def.BuildCost.Scale(0.5f); }
    }

    public void Demolish()
    {
        if (!IsAlive) return;
        IsAlive = false;
        Hp = 0f;
        if (Bar != null) Bar.SetVisible(false);
        BattleManager.I.UnregisterBuilding(this);
        BattleManager.I.Grid.SetBlocked(CellX, CellY, Def.SizeX, Def.SizeY, false);
        if (FxManager.Instance != null)
            FxManager.Instance.Burst(transform.position, GameDB.FactionColor(Faction), 10, 2.2f, 0.12f);
        Destroy(gameObject);
    }

    void UpdateLevelLabel()
    {
        if (subLabel == null) return;
        subLabel.text = Def.IsBase ? ("Lv." + Level) : ("Lv." + Level + (Def.Category == TowerCategory.Barracks ? " · 兵" + ExpLevel : ""));
        if (label != null && Def.IsBase) label.text = Def.Name;
    }

    public void SetSelected(bool on)
    {
        if (selectRing != null) selectRing.gameObject.SetActive(on);
        if (on) ShowBar();
        else if (!Damaged) { if (Bar != null) Bar.SetVisible(false); }
    }

    public override Vector3 AimPoint
    {
        get { return transform.position + new Vector3(0f, WorldH * 0.4f, 0f); }
    }
}
