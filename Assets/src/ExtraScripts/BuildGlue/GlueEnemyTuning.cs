using System.Reflection;
using UnityEngine;

namespace BuildGlue
{
    // Randomised enemy properties. Size drives health; speed can follow size (small = fast).
    //   size   : multiplier on the prefab's scale
    //   health : baseHits * (1 +/- healthSwing) across the size range  (default +/- 50%)
    //   speed  : multiplier on the prefab's moveSpeed, speedRange.x .. speedRange.y (default 0.5x .. 2x)
    [System.Serializable]
    public class EnemyTuning
    {
        [Min(1)] public int baseHits = 3;
        public Vector2 sizeRange = new Vector2(0.75f, 1.5f);
        [Range(0f, 1f)] public float healthSwing = 0.5f;
        public Vector2 speedRange = new Vector2(0.5f, 2f);
        public bool speedFollowsSize = true;
    }

    // EnemyHealth.hitsToKill and EnemyController.moveSpeed are private serialized fields owned by other
    // teams, and neither class has a setter. Rather than edit their files, this sets them by reflection.
    // If a field is renamed, a warning is logged and the enemy simply keeps its prefab values.
    public static class GlueEnemyTuning
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        public static void Apply(GameObject enemy, EnemyTuning tuning, float hpScale = 1f, float speedScale = 1f)
        {
            if (enemy == null || tuning == null) return;

            float u = Random.value;                                         // 0 = smallest, 1 = biggest
            float size = Mathf.Lerp(tuning.sizeRange.x, tuning.sizeRange.y, u);
            float healthMultiplier = Mathf.Lerp(1f - tuning.healthSwing, 1f + tuning.healthSwing, u);
            float speedT = tuning.speedFollowsSize ? 1f - u : Random.value;
            float speedMultiplier = Mathf.Lerp(tuning.speedRange.x, tuning.speedRange.y, speedT) * speedScale;

            enemy.transform.localScale *= size;

            int hits = Mathf.Max(1, Mathf.RoundToInt(tuning.baseHits * healthMultiplier * hpScale));
            EnemyHealth health = enemy.GetComponentInChildren<EnemyHealth>();
            if (health != null)
            {
                SetField(health, "hitsToKill", hits);
                SetField(health, "hitsRemaining", hits);   // Awake has already copied hitsToKill into this
            }

            EnemyController controller = enemy.GetComponent<EnemyController>();
            if (controller != null)
            {
                FieldInfo speed = typeof(EnemyController).GetField("moveSpeed", Flags);
                if (speed != null && speed.FieldType == typeof(float))
                    speed.SetValue(controller, (float)speed.GetValue(controller) * speedMultiplier);
                else
                    Debug.LogWarning("BuildGlue: EnemyController.moveSpeed not found; speed left unchanged.");
            }
        }

        private static void SetField(object target, string name, int value)
        {
            FieldInfo field = target.GetType().GetField(name, Flags);
            if (field != null && field.FieldType == typeof(int)) field.SetValue(target, value);
            else Debug.LogWarning("BuildGlue: field '" + name + "' not found on " + target.GetType().Name + "; health left unchanged.");
        }
    }
}
