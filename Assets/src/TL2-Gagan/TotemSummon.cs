public class TotemSummon : Summon
{
    private bool deployed;
    public TotemSummon() : base("totem")
    {
    }

    public override void UpdateBehavior(SummonContext context)
    {
        if (context == null) return;
        if (!deployed) { Position = context.PlayerPosition; deployed = true; }
        LastBehavior = "Totem holding its deployment position";
    }
}
