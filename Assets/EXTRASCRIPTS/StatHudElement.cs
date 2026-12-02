using TMPro;
using UnityEngine;

// One reusable HUD item for TL4's PlayerStats numbers. Add one per stat you
// want on screen, pick the stat in the Inspector, and type the label prefix.
//   Armor      -> "ARM 3"
//   MoveSpeed  -> "SPD 5.0"
// Lives in the main Assets folder (not Adam.Game) because Adam.Game can't see PlayerStats.
public class StatHudElement : HudElement
{
    public enum Stat { Armor, MoveSpeed, Damage, AttackSpeed, Shards }

    [SerializeField] private TMP_Text label;
    [SerializeField] private Stat stat = Stat.Armor;
    [SerializeField] private string prefix = "ARM";

    private float lastValue = float.NaN;
    private string format;

    public override void Refresh(RunSession session)
    {
        if (label == null) return;

        float value = Read(PlayerStats.Shared);
        if (!float.IsNaN(lastValue) && Mathf.Approximately(value, lastValue)) return;
        lastValue = value;

        if (format == null)
        {
            // Speeds show one decimal; everything else shows whole numbers.
            bool isDecimal = stat == Stat.MoveSpeed || stat == Stat.AttackSpeed;
            format = prefix + (isDecimal ? " {0:0.0}" : " {0:0}");
        }

        label.SetText(format, value);
    }

    private float Read(PlayerStats s)
    {
        switch (stat)
        {
            case Stat.Armor: return s.Armor;
            case Stat.MoveSpeed: return s.MoveSpeed;
            case Stat.Damage: return s.Damage;
            case Stat.AttackSpeed: return s.AttackSpeed;
            case Stat.Shards: return s.Shards;
            default: return 0f;
        }
    }
}