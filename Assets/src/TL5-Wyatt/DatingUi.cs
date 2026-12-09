using UnityEngine;

public static class DatingUi
{
    public static float UserScale = 1f;

    // Which way the raw portrait art faces. The player sits on the left and the
    // suitor on the right, so they are flipped automatically to face each other.
    public static bool PlayerArtFacesRight = true;
    public static bool SuitorArtFacesRight = false;

    public static float Scale
    {
        get
        {
            float auto = Screen.width / 1600f;
            return Mathf.Clamp(auto, 0.45f, 3f) * Mathf.Clamp(UserScale, 0.4f, 3f);
        }
    }

    public static float Margin      { get { return 24f * Scale; } }
    public static float CardWidth   { get { return 460f * Scale; } }
    public static float CardSpacing { get { return 380f * Scale; } }
    public static float CardHeight  { get { return 640f * Scale; } }
    public static float CardTop     { get { return 96f * Scale; } }
    public static float Row         { get { return 36f * Scale; } }

    // Gap between the player panel (left) and the suitor card (right).
    public static float Gap { get { return 60f * Scale; } }

    // Suitor card sits right of centre, player panel sits left of centre.
    public static float CardX   { get { return Screen.width * 0.5f + Gap * 0.5f; } }
    public static float PlayerX { get { return Screen.width * 0.5f - Gap * 0.5f - CardWidth; } }

    // Draws a texture scaled to fit inside r, optionally mirrored horizontally.
    public static void DrawPortrait(Rect r, Texture2D tex, bool flip)
    {
        if (tex == null) return;
        float aspect = (float)tex.width / tex.height;
        float w = r.width;
        float h = w / aspect;
        if (h > r.height) { h = r.height; w = h * aspect; }
        Rect fit = new Rect(r.x + (r.width - w) * 0.5f, r.y + (r.height - h) * 0.5f, w, h);
        Rect uv = flip ? new Rect(1f, 0f, -1f, 1f) : new Rect(0f, 0f, 1f, 1f);
        GUI.DrawTextureWithTexCoords(fit, tex, uv);
    }

    private static int cachedSize = -1;
    private static GUIStyle title, body, button, header;

    private static void Rebuild()
    {
        int fs = Mathf.Max(9, Mathf.RoundToInt(17f * Scale));
        if (fs == cachedSize && title != null) return;
        cachedSize = fs;

        title = new GUIStyle(GUI.skin.label);
        title.fontSize = fs + 5;
        title.fontStyle = FontStyle.Bold;
        title.wordWrap = true;

        body = new GUIStyle(GUI.skin.label);
        body.fontSize = fs;
        body.wordWrap = true;

        button = new GUIStyle(GUI.skin.button);
        button.fontSize = fs;

        header = new GUIStyle(GUI.skin.label);
        header.fontSize = fs + 2;
        header.wordWrap = true;
    }

    public static GUIStyle Title  { get { Rebuild(); return title; } }
    public static GUIStyle Body   { get { Rebuild(); return body; } }
    public static GUIStyle Button { get { Rebuild(); return button; } }
    public static GUIStyle Header { get { Rebuild(); return header; } }
}
