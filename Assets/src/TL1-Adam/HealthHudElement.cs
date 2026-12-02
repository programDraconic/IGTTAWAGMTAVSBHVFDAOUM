using TMPro;
using UnityEngine;

// Shows "HP 80/100" and, optionally, a bar that shrinks from the right.
public class HealthHudElement : HudElement
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private RectTransform barFill;   // optional; set its Pivot X to 0 so it shrinks to the left

    private int lastHealth = int.MinValue;
    private int lastMax = int.MinValue;

    public override void Refresh(RunSession session)
    {
        PlayerStatsData stats = session.Data.Get<PlayerStatsData>();
        if (stats.health == lastHealth && stats.maxHealth == lastMax) return;

        lastHealth = stats.health;
        lastMax = stats.maxHealth;

        if (label != null)
            label.SetText("HP {0}/{1}", stats.health, stats.maxHealth);

        if (barFill != null)
        {
            float fraction = stats.maxHealth > 0 ? Mathf.Clamp01(stats.health / (float)stats.maxHealth) : 0f;
            barFill.localScale = new Vector3(fraction, 1f, 1f);
        }
    }
}
