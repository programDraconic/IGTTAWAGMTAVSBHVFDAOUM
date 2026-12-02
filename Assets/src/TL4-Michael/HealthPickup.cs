using UnityEngine;
public class HealthPickup : Pickup
{
    public override string Collect(PlayerStats player)
    {
        int gained = player.RestoreHealth(20);
        return "Collected health: +" + gained;
    }
    public override Color GetColor() { return Color.green; }
}

