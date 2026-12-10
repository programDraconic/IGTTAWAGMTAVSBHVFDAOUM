using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gagan.Summons
{
    // A small combat encounter using the team's existing player, weapons and enemies.
    public sealed class CombatArenaController : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private EnemyHealth[] enemies;
        public Transform Player => player;
        public bool Ready { get; private set; }
        public int RemainingEnemies
        {
            get
            {
                int count = 0;
                if (enemies != null)
                    foreach (var enemy in enemies)
                        if (enemy != null && !enemy.IsDead && enemy.gameObject.activeInHierarchy) count++;
                return count;
            }
        }
        private IEnumerator Start()
        {
            // Let the normal development bootstrap finish first, when present.
            yield return null;
            if (RunSessionRunner.Instance == null && !SceneManager.GetSceneByName(SceneFlow.RuntimeSceneName).isLoaded)
            {
                LaunchIntent.Begin(LaunchMode.NewGame);
                LaunchIntent.DevScene = gameObject.scene.name;
                yield return SceneManager.LoadSceneAsync(SceneFlow.RuntimeSceneName, LoadSceneMode.Additive);
            }
            foreach (var demo in FindObjectsByType<PickupBindingDemo>()) demo.ShowDebugControls = false;
            Ready = player != null && enemies != null && enemies.Length > 0;
                if (!Ready) Debug.LogError("Combat arena needs its player and authored enemies.", this);
        }
        public bool CompleteRound()
        {
            var flow = SceneFlow.Instance;
            if (!Ready || RemainingEnemies != 0 || flow == null || flow.IsTransitioning ||
                flow.CurrentStep == null || flow.CurrentStep.type != StageType.Combat) return false;
            return flow.CompleteStage(StageOutcome.Success);
        }
        private void OnGUI()
        {
            if (!Ready || (Time.timeScale <= 0f && PlayerStats.Shared.PendingLevelUps > 0)) return;
            var runner = RunSessionRunner.Instance;
            if (runner == null || !runner.Session.IsRunActive) return;
            float width = Mathf.Min(340f, Mathf.Max(180f, Screen.width - 220f));
            GUILayout.BeginArea(new Rect(12, 12, width, 125), GUI.skin.box);
            GUILayout.Label(RemainingEnemies > 0 ? "Defeat the enemies: " + RemainingEnemies + " left" : "Area cleared!");
            GUILayout.Label("WASD / arrows to move. Aim and click to shoot.");
            GUILayout.Label("Your selected summon attacks automatically.");
            if (RemainingEnemies == 0 && GUILayout.Button("Continue to dating")) CompleteRound();
            GUILayout.EndArea();
        }
    }
}
