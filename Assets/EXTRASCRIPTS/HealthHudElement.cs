using TMPro;
using UnityEngine;

// Shows "HP 80/100" and, optionally, a bar. Reads TL4's PlayerStats.Shared.
// Lives in the main Assets folder (not Adam.Game) because Adam.Game can't see PlayerStats.
public class HealthHudElement : HudElement
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private RectTransform barFill;   // optional; set its Pivot X to 0

    private int lastHealth = int.MinValue;
    private int lastMax = int.MinValue;

    public override void Refresh(RunSession session)
    {
        PlayerStats stats = PlayerStats.Shared;
        if (stats.Health == lastHealth && stats.MaxHealth == lastMax) return;

        lastHealth = stats.Health;
        lastMax = stats.MaxHealth;

        if (label != null)
            label.SetText("HP {0}/{1}", stats.Health, stats.MaxHealth);

        if (barFill != null)
        {
            float fraction = stats.MaxHealth > 0 ? Mathf.Clamp01(stats.Health / (float)stats.MaxHealth) : 0f;
            barFill.localScale = new Vector3(fraction, 1f, 1f);
        }
    }
}