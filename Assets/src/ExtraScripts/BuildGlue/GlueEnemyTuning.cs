
using System.Reflection;
using UnityEngine;

namespace BuildGlue
{
    [System.Serializable]
    public class EnemyTuning
    {
        public Vector2 sizeRange =
            new Vector2(0.75f, 1.5f);

        public Vector2 speedRange =
            new Vector2(0.5f, 2f);

        public bool speedFollowsSize = true;
    }

    public static class GlueEnemyTuning
    {
        private const BindingFlags Flags =
            BindingFlags.Instance |
            BindingFlags.NonPublic |
            BindingFlags.Public;

        public static void Apply(
            GameObject enemy,
            EnemyTuning tuning,
            float hpScale = 1f,
            float speedScale = 1f)
        {
            if (enemy == null || tuning == null)
                return;

            // Random enemy size.
            float u = Random.value;

            float size = Mathf.Lerp(
                tuning.sizeRange.x,
                tuning.sizeRange.y,
                u
            );

            enemy.transform.localScale *= size;

            // Keep health from the enemy prefab.
            // Enemy 1: 1 hit
            // Sniper Enemy: 3 hits
            // Bomb Enemy: 5 hits

            // Random enemy speed.
            float speedT = tuning.speedFollowsSize
                ? 1f - u
                : Random.value;

            float speedMultiplier = Mathf.Lerp(
                tuning.speedRange.x,
                tuning.speedRange.y,
                speedT
            ) * speedScale;

            EnemyController controller =
                enemy.GetComponent<EnemyController>();

            if (controller != null)
            {
                FieldInfo speed =
                    typeof(EnemyController)
                    .GetField("moveSpeed", Flags);

                if (speed != null &&
                    speed.FieldType == typeof(float))
                {
                    speed.SetValue(
                        controller,
                        (float)speed.GetValue(controller)
                        * speedMultiplier
                    );
                }
                else
                {
                    Debug.LogWarning(
                        "Enemy moveSpeed not found."
                    );
                }
            }
        }
    }
}
