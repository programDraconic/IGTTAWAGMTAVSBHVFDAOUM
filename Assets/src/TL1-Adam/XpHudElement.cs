using TMPro;
using UnityEngine;

// Shows "XP 120".
public class XpHudElement : HudElement
{
    [SerializeField] private TMP_Text label;

    private int lastXp = int.MinValue;

    public override void Refresh(RunSession session)
    {
        int xp = session.Data.Get<PlayerStatsData>().xp;
        if (xp == lastXp) return;

        lastXp = xp;
        if (label != null) label.SetText("XP {0}", xp);
    }
}
