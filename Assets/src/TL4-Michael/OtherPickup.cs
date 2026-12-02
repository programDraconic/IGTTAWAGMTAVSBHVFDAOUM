using UnityEngine;
public class OtherPickup : Pickup
{
    public override string Collect(PlayerStats player)
    {
        player.OtherRewards++;
        return "Collected a special reward";
    }
    public override Color GetColor() { return Color.yellow; }
}
