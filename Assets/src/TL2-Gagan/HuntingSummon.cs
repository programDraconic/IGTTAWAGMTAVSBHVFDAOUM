public class HuntingSummon : Summon
{
    private bool positioned;
    public HuntingSummon() : base("hunting")
    {
    }

    public override void UpdateBehavior(SummonContext context)
    {
        if (context == null) return;
        if (!positioned) { Position = context.PlayerPosition; positioned = true; }
        Position = UnityEngine.Vector2.MoveTowards(Position,
            context.TargetPosition ?? context.PlayerPosition, 4f * context.DeltaTime);
        if (string.IsNullOrEmpty(context.ValidTargetId))
        {
            LastBehavior = "Hunting: no valid target";
            return;
        }

        LastBehavior = "Hunting target: " + context.ValidTargetId;
    }
}
