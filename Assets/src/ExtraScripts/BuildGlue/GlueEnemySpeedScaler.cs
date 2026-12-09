using System.Reflection;
using UnityEngine;

namespace BuildGlue
{
    // Makes enemies converge fast, then settle once they are on camera:
    //   off camera -> offscreenMultiplier x their speed   (default 3x)
    //   on camera  -> onscreenMultiplier  x their speed   (default 1.5x)
    // "Their speed" is whatever the enemy had when this was added (prefab speed after the random tuning).
    // EnemyController.moveSpeed is private, so it is set by reflection; GlueEnemySteering and the
    // controller read the changed value automatically. The spawner adds this to each enemy it spawns.
    [RequireComponent(typeof(EnemyController))]
    public class GlueEnemySpeedScaler : MonoBehaviour
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private EnemyController controller;
        private FieldInfo speedField;
        private float baseSpeed;
        private float offscreenMultiplier = 3f;
        private float onscreenMultiplier = 1.5f;
        private int lastState = -1;   // -1 unknown, 0 off camera, 1 on camera

        private void Awake()
        {
            controller = GetComponent<EnemyController>();
            speedField = typeof(EnemyController).GetField("moveSpeed", Flags);
            if (speedField == null || speedField.FieldType != typeof(float))
            {
                Debug.LogWarning("BuildGlue: EnemyController.moveSpeed not found; speed scaling disabled.", this);
                enabled = false;
                return;
            }
            baseSpeed = (float)speedField.GetValue(controller);
        }

        public void Configure(float offscreen, float onscreen)
        {
            offscreenMultiplier = offscreen;
            onscreenMultiplier = onscreen;
            lastState = -1;   // re-apply on the next frame
        }

        private void Update()
        {
            Camera cam = Camera.main;
            if (cam == null || controller == null || controller.IsDead) return;

            Vector3 view = cam.WorldToViewportPoint(transform.position);
            bool onScreen = view.z > 0f && view.x >= 0f && view.x <= 1f && view.y >= 0f && view.y <= 1f;
            int state = onScreen ? 1 : 0;
            if (state == lastState) return;

            lastState = state;
            speedField.SetValue(controller, baseSpeed * (onScreen ? onscreenMultiplier : offscreenMultiplier));
        }
    }
}
