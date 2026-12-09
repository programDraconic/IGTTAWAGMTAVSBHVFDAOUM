using UnityEngine;

public class SuitorView : MonoBehaviour
{
    private Suitor suitor;
    private DatingController controller;
    private int slot;
    private string lastLine = "";
    private string lastAction = "";
    private int lastDelta;
    private Mood lastMood = Mood.Neutral;
    private Texture2D portrait;
    private Texture2D playerPortrait;

    private static readonly RelationshipStage[] RewardStages =
    {
        RelationshipStage.Tolerating,
        RelationshipStage.Warm,
        RelationshipStage.Approving,
        RelationshipStage.Betrothed,
    };

    private Texture2D LoadPortrait(Mood mood)
    {
        Texture2D t = Resources.Load<Texture2D>("Portraits/" + suitor.Id + "_" + mood);
        return t != null ? t : Resources.Load<Texture2D>("Portraits/" + suitor.Id);
    }

    // Player art: Resources/Portraits/player_<Mood>.png, falling back to player.png
    private static Texture2D LoadPlayerPortrait(Mood mood)
    {
        Texture2D t = Resources.Load<Texture2D>("Portraits/player_" + mood);
        return t != null ? t : Resources.Load<Texture2D>("Portraits/player");
    }

    public void Bind(Suitor boundSuitor, int slotIndex, DatingController owningController)
    {
        suitor = boundSuitor;
        slot = slotIndex;
        controller = owningController;
        gameObject.name = "SuitorCard - " + boundSuitor.DisplayName;
        lastLine = "";
        lastAction = "";
        lastDelta = 0;
        lastMood = Mood.Neutral;
        portrait = LoadPortrait(Mood.Neutral);
        playerPortrait = LoadPlayerPortrait(Mood.Neutral);
    }

    private void Select()
    {
        controller.SelectSuitor(slot);
    }

    private void OnGUI()
    {
        if (suitor == null) return;
        DrawPlayerPanel();
        DrawSuitorCard();
    }

    // ---------- Left: the vampire shrimp (player) ----------
    private void DrawPlayerPanel()
    {
        float s = DatingUi.Scale;
        float pad = 14f * s;
        float w = DatingUi.CardWidth;
        float x = DatingUi.PlayerX;
        float y = DatingUi.CardTop;
        float inner = w - pad * 2f;

        GUI.Box(new Rect(x, y, w, DatingUi.CardHeight), GUIContent.none);

        float portraitHeight = 280f * s;
        DatingUi.DrawPortrait(new Rect(x + pad, y + pad, inner, portraitHeight),
                              playerPortrait, !DatingUi.PlayerArtFacesRight);
        float cy = y + pad + portraitHeight;

        GUI.Label(new Rect(x + pad, cy, inner, 32f * s), "You", DatingUi.Title);
        cy += 36f * s;

        GUI.Label(new Rect(x + pad, cy, inner, 24f * s),
                  lastAction.Length > 0 ? lastAction : "Choose a gift or start talking.", DatingUi.Body);
        cy += 30f * s;

        GUI.Label(new Rect(x + pad, cy, inner, 26f * s),
                  "Rewards from " + suitor.DisplayName + ":", DatingUi.Header);
        cy += 28f * s;

        Color old = GUI.color;
        foreach (RelationshipStage stage in RewardStages)
        {
            bool reached = suitor.State.Stage >= stage;
            GUI.color = reached ? Color.white : new Color(1f, 1f, 1f, 0.55f);
            GUI.Label(new Rect(x + pad, cy, inner, 40f * s),
                      (reached ? "[x] " : "[ ] ") + stage + ": " + controller.RewardFor(stage),
                      DatingUi.Body);
            cy += 40f * s;
        }
        GUI.color = old;
    }

    // ---------- Right: the person being dated ----------
    private void DrawSuitorCard()
    {
        float s = DatingUi.Scale;
        float pad = 14f * s;
        float w = DatingUi.CardWidth;
        float x = DatingUi.CardX;
        float y = DatingUi.CardTop;
        float inner = w - pad * 2f;

        GUI.Box(new Rect(x, y, w, DatingUi.CardHeight), GUIContent.none);

        float portraitHeight = 150f * s;
        DatingUi.DrawPortrait(new Rect(x + pad, y + pad, inner, portraitHeight),
                              portrait, DatingUi.SuitorArtFacesRight);
        float cy = y + pad + portraitHeight;
        GUI.Label(new Rect(x + pad, cy, inner, 32f * s), suitor.DisplayName, DatingUi.Title);
        cy += 36f * s;

        GUI.Label(new Rect(x + pad, cy, inner, 24f * s),
                  "Stage: " + suitor.State.Stage, DatingUi.Body);
        cy += 24f * s;
        GUI.Label(new Rect(x + pad, cy, inner, 24f * s),
                  "Affection: " + suitor.State.Affection +
                  "   (next stage in " + suitor.State.AffectionToNextStage() + ")", DatingUi.Body);
        cy += 32f * s;

        if (GUI.Button(new Rect(x + pad, cy, inner, 32f * s), "Begin Conversation", DatingUi.Button))
        {
            Select();
            lastAction = "You start talking...";
            Show(controller.BeginConversation());
            lastDelta = suitor.LastDelta;
        }
        cy += DatingUi.Row;

        foreach (Gift gift in Gift.Catalogue)
        {
            if (GUI.Button(new Rect(x + pad, cy, inner, 32f * s), "Gift: " + gift.DisplayName, DatingUi.Button))
            {
                Select();
                lastAction = "You offer: " + gift.DisplayName;
                Show(controller.OfferGift(gift));
                lastDelta = suitor.LastDelta;
            }
            cy += DatingUi.Row;
        }

        if (GUI.Button(new Rect(x + pad, cy, inner, 32f * s), "Advance Relationship", DatingUi.Button))
        {
            Select();
            bool moved = controller.Advance();
            lastAction = "You ask to take things further.";
            lastLine = moved
                ? "-> advanced to " + suitor.State.Stage
                : "-> not enough affection yet";
            lastMood = moved ? Mood.Delighted : Mood.Annoyed;
            lastDelta = 0;
            playerPortrait = LoadPlayerPortrait(lastMood);
        }
        cy += DatingUi.Row;

        if (GUI.Button(new Rect(x + pad, cy, inner, 32f * s), "Reset Affection", DatingUi.Button))
        {
            Select();
            controller.ResetCurrentAffection();
            lastAction = "You wipe the slate clean with " + suitor.DisplayName + ".";
            lastLine = "-> affection and stage reset";
            lastMood = Mood.Neutral;
            lastDelta = 0;
            portrait = LoadPortrait(Mood.Neutral);
            playerPortrait = LoadPlayerPortrait(Mood.Neutral);
        }
        cy += DatingUi.Row + 6f * s;

        string delta = lastDelta != 0
            ? "   (" + (lastDelta > 0 ? "+" : "") + lastDelta + " affection)"
            : "";
        GUI.Label(new Rect(x + pad, cy, inner, DatingUi.CardHeight - (cy - y) - pad),
                  "[" + lastMood + "]  " + lastLine + delta, DatingUi.Body);
    }

    private void Show(Reaction reaction)
    {
        if (reaction == null) return;
        lastLine = reaction.Line;
        lastMood = reaction.Mood;
        portrait = LoadPortrait(reaction.Mood);
        // The player's expression mirrors how the suitor took it.
        playerPortrait = LoadPlayerPortrait(reaction.Mood);
    }
}
