using System.Collections.Generic;

public class RelationshipState
{
    private int affection;
    private RelationshipStage stage;
    private readonly List<Gift> giftHistory = new List<Gift>();
    private int restoredGifts;
    private bool talkedThisVisit;

    private static readonly int[] Thresholds = { 0, 4, 10, 18, 28 };

    public int Affection { get { return affection; } }
    public RelationshipStage Stage { get { return stage; } }
    public IReadOnlyList<Gift> GiftHistory { get { return giftHistory; } }
    public int GiftsGiven { get { return restoredGifts + giftHistory.Count; } }

    public bool HasDated
    {
        get { return GiftsGiven > 0 || affection > 0 || stage != RelationshipStage.Hostile; }
    }

    public void BeginVisit() { talkedThisVisit = false; }

    public void Reset()
    {
        affection = 0;
        stage = RelationshipStage.Hostile;
        giftHistory.Clear();
        restoredGifts = 0;
        talkedThisVisit = false;
    }

    public int RecordConversation()
    {
        if (talkedThisVisit) return 0;
        talkedThisVisit = true;
        affection += 1;
        return 1;
    }

    public void Record(Gift gift, int delta)
    {
        giftHistory.Add(gift);
        affection += delta;
        if (affection < 0) affection = 0;
    }

    public bool TryAdvanceStage()
    {
        int next = (int)stage + 1;
        if (next > (int)RelationshipStage.Betrothed) return false;
        if (affection < Thresholds[next]) return false;
        stage = (RelationshipStage)next;
        return true;
    }

    public int AffectionToNextStage()
    {
        int next = (int)stage + 1;
        if (next > (int)RelationshipStage.Betrothed) return 0;
        int needed = Thresholds[next] - affection;
        return needed < 0 ? 0 : needed;
    }

    public RelationshipSnapshot Capture()
    {
        return new RelationshipSnapshot(affection, stage, GiftsGiven);
    }

    public void Restore(RelationshipSnapshot snapshot)
    {
        affection = snapshot.Affection;
        stage = snapshot.Stage;
        giftHistory.Clear();
        restoredGifts = snapshot.GiftsGiven;
    }
}

public class RelationshipSnapshot
{
    public readonly int Affection;
    public readonly RelationshipStage Stage;
    public readonly int GiftsGiven;

    public RelationshipSnapshot(int affection, RelationshipStage stage, int giftsGiven)
    {
        Affection = affection;
        Stage = stage;
        GiftsGiven = giftsGiven;
    }
}
