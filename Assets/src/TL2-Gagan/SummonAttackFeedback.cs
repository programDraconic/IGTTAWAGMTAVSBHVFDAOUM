using System.Collections.Generic;
using UnityEngine;

namespace Gagan.Summons
{
    // Cosmetic only. The weapon adapter remains the only place that applies hits.
    // The owning controller advances these effects only while simulation is running.
    [DisallowMultipleComponent]
    public sealed class SummonAttackFeedback : MonoBehaviour
    {
        public const float FlightSeconds = 0.22f;
        public const float ImpactSeconds = 0.18f;
        private sealed class Shot
        {
            public GameObject Root;
            public LineRenderer Bolt;
            public LineRenderer Ring;
            public Vector3 From;
            public Vector3 To;
            public float Age;
        }
        private readonly List<Shot> shots = new List<Shot>();
        private Material material;
        public int ActiveShotCount => shots.Count;

        public void ShowShot(Vector3 from, Vector3 to)
        {
            if (material == null)
            {
                var shader = Shader.Find("Sprites/Default");
                if (shader == null) return;
                material = new Material(shader) { name = "Summon bolt material", hideFlags = HideFlags.DontSave };
            }
            var root = new GameObject("Summon attack bolt");
            root.transform.SetParent(transform, false);
            var shot = new Shot { Root = root, From = from, To = to };
            shot.Bolt = MakeLine(root, "Bolt", 0.12f, new Color(1f, 0.95f, 0.35f));
            shot.Bolt.positionCount = 2;
            shot.Ring = MakeLine(root, "Hit flash", 0.065f, Color.white);
            shot.Ring.loop = true;
            shot.Ring.positionCount = 16;
            shot.Ring.enabled = false;
            shots.Add(shot);
            Draw(shot);
        }
        private LineRenderer MakeLine(GameObject root, string label, float width, Color color)
        {
            var child = new GameObject(label);
            child.transform.SetParent(root.transform, false);
            var line = child.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.useWorldSpace = true;
            line.startWidth = line.endWidth = width;
            line.startColor = line.endColor = color;
            line.numCapVertices = 4;
            line.sortingOrder = 100;
            return line;
        }
        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var shot = shots[i];
                shot.Age += deltaTime;
                if (shot.Age >= FlightSeconds + ImpactSeconds)
                {
                    shot.Root.SetActive(false);
                    Destroy(shot.Root);
                    shots.RemoveAt(i);
                }
                else Draw(shot);
            }
        }
        private static void Draw(Shot shot)
        {
            float travel = Mathf.Clamp01(shot.Age / FlightSeconds);
            if (shot.Age < FlightSeconds)
            {
                var direction = (shot.To - shot.From).normalized;
                var head = Vector3.Lerp(shot.From, shot.To, travel);
                // A short bright streak travels from summon to the stored hit point.
                shot.Bolt.SetPosition(0, head - direction * 0.32f);
                shot.Bolt.SetPosition(1, head + direction * 0.08f);
                return;
            }
            shot.Bolt.enabled = false;
            shot.Ring.enabled = true;
            float fade = Mathf.Clamp01((shot.Age - FlightSeconds) / ImpactSeconds);
            float radius = Mathf.Lerp(0.12f, 0.4f, fade);
            var color = new Color(1f, 0.95f, 0.55f, 1f - fade);
            shot.Ring.startColor = shot.Ring.endColor = color;
            for (int i = 0; i < shot.Ring.positionCount; i++)
            {
                float angle = i * Mathf.PI * 2f / shot.Ring.positionCount;
                shot.Ring.SetPosition(i, shot.To + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius);
            }
        }
        public void Clear()
        {
            foreach (var shot in shots)
            {
                if (shot.Root == null) continue;
                shot.Root.SetActive(false);
                Destroy(shot.Root);
            }
            shots.Clear();
        }
        private void OnDestroy()
        {
            Clear();
            if (material != null) Destroy(material);
        }
    }
}
