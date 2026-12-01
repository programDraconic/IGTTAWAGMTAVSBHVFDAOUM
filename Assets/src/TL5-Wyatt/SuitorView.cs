using UnityEngine;

public class SuitorView : MonoBehaviour
{
    private Suitor suitor;
    private DatingController controller;
    private int slot;
    private string lastLine = "";
    private Mood lastMood = Mood.Neutral;
    private Texture2D portrait;

    private Texture2D LoadPortrait(Mood mood)
    {
        Texture2D t = Resources.Load<Texture2D>("Portraits/" + suitor.Id + "_" + mood);
        return t != null ? t : Resources.Load<Texture2D>("Portraits/" + suitor.Id);
    }

    public void Bind(Suitor boundSuitor, int slotIndex, DatingController owningController)
    {
        suitor = boundSuitor;
        slot = slotIndex;
        controller = owningController;
        gameObject.name = "SuitorCard - " + boundSuitor.DisplayName;
        lastLine = "";
        lastMood = Mood.Neutral;
        portrait = LoadPortrait(Mood.Neutral);
    }

    private void Select()
    {
        controller.SelectSuitor(slot);
    }

    private void OnGUI()
    {
        if (suitor == null) return;

        float s = DatingUi.Scale;
        float pad = 14f * s;
        float w = DatingUi.CardWidth;
        float x = (Screen.width - w) * 0.5f;
        float y = DatingUi.CardTop;
        float inner = w - pad * 2f;

        GUI.Box(new Rect(x, y, w, DatingUi.CardHeight), GUIContent.none);

        float portraitHeight = 150f * s;
        if (portrait != null)
            GUI.DrawTexture(new Rect(x + pad, y + pad, inner, portraitHeight), portrait, ScaleMode.ScaleToFit);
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
            Show(controller.BeginConversation());
        }
        cy += DatingUi.Row;

        foreach (Gift gift in Gift.Catalogue)
        {
            if (GUI.Button(new Rect(x + pad, cy, inner, 32f * s), "Gift: " + gift.DisplayName, DatingUi.Button))
            {
                Select();
                Show(controller.OfferGift(gift));
            }
            cy += DatingUi.Row;
        }

        if (GUI.Button(new Rect(x + pad, cy, inner, 32f * s), "Advance Relationship", DatingUi.Button))
        {
            Select();
            bool moved = controller.Advance();
            lastLine = moved
                ? "-> advanced to " + suitor.State.Stage
                : "-> not enough affection yet";
            lastMood = moved ? Mood.Delighted : Mood.Annoyed;
        }
        cy += DatingUi.Row + 6f * s;

        GUI.Label(new Rect(x + pad, cy, inner, DatingUi.CardHeight - (cy - y) - pad),
                  "[" + lastMood + "]  " + lastLine, DatingUi.Body);
    }

    private void Show(Reaction reaction)
    {
        if (reaction == null) return;
        lastLine = reaction.Line;
        lastMood = reaction.Mood;
        portrait = LoadPortrait(reaction.Mood);
    }
}
