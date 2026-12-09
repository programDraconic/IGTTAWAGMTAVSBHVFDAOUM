using UnityEngine;

namespace BuildGlue
{
    // Edge-of-screen arrows pointing at enemies that are off-screen, plus an enemies-left counter.
    // When the area is cleared it points at the exit instead. Drawn with IMGUI so it needs no canvas.
    // The PoolEnemySpawner adds this automatically.
    [RequireComponent(typeof(PoolEnemySpawner))]
    public class EnemyDirectionArrows : MonoBehaviour
    {
        [SerializeField, Min(8f)] private float arrowSize = 30f;
        [SerializeField, Min(0f)] private float edgeInset = 40f;
        [SerializeField] private Color enemyColor = new Color(1f, 0.35f, 0.2f, 0.9f);
        [SerializeField] private Color exitColor = new Color(0.4f, 1f, 0.5f, 0.95f);

        private PoolEnemySpawner spawner;
        private Texture2D arrow;
        private GUIStyle counterStyle;

        private void Awake()
        {
            spawner = GetComponent<PoolEnemySpawner>();
        }

        private void OnDestroy()
        {
            if (arrow != null) Destroy(arrow);
        }

        private void OnGUI()
        {
            if (spawner == null || !PoolEnemySpawner.SimulationRunning()) return;

            Camera cam = Camera.main;
            if (cam == null) return;
            if (arrow == null) arrow = MakeArrow();

            DrawCounter();

            if (spawner.Cleared)
            {
                GameObject exit = spawner.ExitObject;
                if (exit != null && exit.activeInHierarchy)
                    DrawIfOffscreen(cam, exit.transform.position, exitColor);
                return;
            }

            foreach (EnemyController enemy in spawner.Alive)
            {
                if (enemy == null || enemy.IsDead) continue;
                DrawIfOffscreen(cam, enemy.transform.position, enemyColor);
            }
        }

        private void DrawCounter()
        {
            if (counterStyle == null)
            {
                counterStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.UpperCenter,
                    fontSize = 22,
                    fontStyle = FontStyle.Bold
                };
                counterStyle.normal.textColor = Color.white;
            }

            string text = spawner.Cleared
                ? "Area cleared! Head to the exit"
                : "Enemies left: " + spawner.RemainingEnemies;
            GUI.Label(new Rect(0f, 8f, Screen.width, 36f), text, counterStyle);
        }

        private void DrawIfOffscreen(Camera cam, Vector3 worldPosition, Color color)
        {
            Vector3 viewport = cam.WorldToViewportPoint(worldPosition);
            if (viewport.z > 0f && viewport.x > 0.01f && viewport.x < 0.99f &&
                viewport.y > 0.01f && viewport.y < 0.99f) return;   // on screen

            Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Vector3 screen = cam.WorldToScreenPoint(worldPosition);
            Vector2 direction = new Vector2(screen.x, screen.y) - center;
            if (viewport.z < 0f) direction = -direction;
            if (direction.sqrMagnitude < 0.01f) return;

            float halfW = Mathf.Max(1f, center.x - edgeInset);
            float halfH = Mathf.Max(1f, center.y - edgeInset);
            float scale = Mathf.Min(
                Mathf.Abs(direction.x) > 0.001f ? halfW / Mathf.Abs(direction.x) : float.MaxValue,
                Mathf.Abs(direction.y) > 0.001f ? halfH / Mathf.Abs(direction.y) : float.MaxValue);
            Vector2 edge = center + direction * scale;

            // IMGUI has y pointing down; its rotation is clockwise.
            Vector2 guiPoint = new Vector2(edge.x, Screen.height - edge.y);
            float angle = Mathf.Atan2(-direction.y, direction.x) * Mathf.Rad2Deg;

            Matrix4x4 saved = GUI.matrix;
            Color savedColor = GUI.color;
            GUIUtility.RotateAroundPivot(angle, guiPoint);
            GUI.color = color;
            GUI.DrawTexture(new Rect(guiPoint.x - arrowSize * 0.5f, guiPoint.y - arrowSize * 0.5f, arrowSize, arrowSize), arrow);
            GUI.color = savedColor;
            GUI.matrix = saved;
        }

        // A white triangle pointing right (+x); tinted at draw time.
        private static Texture2D MakeArrow()
        {
            const int size = 32;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float halfHeight = (size - 1 - x) * 0.5f;           // narrows toward the tip at the right
                    bool inside = Mathf.Abs(y - (size - 1) * 0.5f) <= halfHeight;
                    texture.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            }
            texture.Apply();
            return texture;
        }
    }
}
