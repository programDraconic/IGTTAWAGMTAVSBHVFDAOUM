using TMPro;
using UnityEngine;

// Shows "LV 3  XP 40/200". Reads TL4's PlayerStats.Shared.
public class XpHudElement : HudElement
{
    [SerializeField] private TMP_Text label;

    private int lastLevel = int.MinValue;
    private int lastXp = int.MinValue;

    public override void Refresh(RunSession session)
    {
        PlayerStats stats = PlayerStats.Shared;
        if (stats.Level == lastLevel && stats.XP == lastXp) return;

        lastLevel = stats.Level;
        lastXp = stats.XP;

        if (label != null)
            label.SetText("LV {0}  XP {1}/{2}", stats.Level, stats.XP, stats.XPToNextLevel);
    }
}