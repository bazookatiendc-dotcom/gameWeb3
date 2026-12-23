using UnityEngine;

/// <summary>Các hiệu ứng dùng chung của combat, nằm trong Resources/CombatFx để code nào cũng lấy được.</summary>
public class CombatFx : ScriptableObject
{
    public Material glow;
    public SpriteFx slash;
    public SpriteFx impact;
    public SpriteFx shockwave;
    public SpriteFx thunder;
    public SpriteFx firePillar;
    public SpriteFx crack;
    public SpriteFx puff;
    public SpriteFx orb;
    public SpriteFx telegraph;
    public SpriteFx lane;

    private static CombatFx instance;
    public static CombatFx Instance => instance != null ? instance : instance = Resources.Load<CombatFx>("CombatFx");
}
