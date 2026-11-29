public class RevengeSummon : Summon
{
    public RevengeSummon() : base("revenge")
    {
    }

    public override void UpdateBehavior(SummonContext context)
    {
        if (context == null) return;
        Position = context.PlayerPosition + new UnityEngine.Vector2(-1f, 0f);
        LastBehavior = context.RevengeTriggered
            ? "Revenge response triggered"
            : "Revenge waiting for its trigger";
    }
}
