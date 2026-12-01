using UnityEngine;

public abstract class Entity : MonoBehaviour
{
    public Faction Faction;
    public bool IsAlive = true;
    public float Hp;
    public float MaxHp;
    public WorldBar Bar;

    public virtual float Defense { get { return 0f; } }
    public virtual Vector3 AimPoint { get { return transform.position; } }

    public abstract void TakeDamage(float amount, Faction from, Vector3 hitDir);

    protected void ShowBar()
    {
        if (Bar != null && IsAlive) Bar.SetVisible(true);
    }

    protected void RefreshBar()
    {
        if (Bar != null && IsAlive)
        {
            Bar.Set(Mathf.Clamp01(Hp / MaxHp));
        }
    }
}
