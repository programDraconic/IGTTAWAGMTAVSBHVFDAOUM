using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using TL6.PlayerCore;

namespace Gagan.Summons
{
    [DisallowMultipleComponent]
    public sealed class SummonGameController : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private Sprite summonSprite;
        [SerializeField] private GameObject summonPrefab;
        [SerializeField] private string selectedId = "orbiting";
        [SerializeField] private bool standaloneDemo;
        [SerializeField] private bool showDemoControls;
        private SummonFacade facade;
        private RunSession session;
        private DatingController dating;
        private System.Collections.Generic.Dictionary<string, RelationshipSnapshot> lastDatingState;
        private bool datingSaveWarning;
        private GameObject visual;
        private SummonAttackFeedback attackFeedback;
        private PlayerHealthController playerHealth;
        private int lastHealth;
        private float revengeSeconds;
        private bool dead;
        private bool started;
        private bool demoRunEnabled = true;
        private float searchAt;
        private float bindAt;
        private System.Guid runId;
        private RunSession previousSession;
        private Texture2D generatedTexture;
        private Sprite generatedSprite;
        private EnemyHealth[] enemies = new EnemyHealth[0];
        private string message = "Unlock a summon to begin.";
        public SummonFacade Facade => facade;
        public bool HasRuntimeSummon => visual != null;

        private void Awake()
        {
            attackFeedback = GetComponent<SummonAttackFeedback>();
            if (attackFeedback == null) attackFeedback = gameObject.AddComponent<SummonAttackFeedback>();
            string saveName = standaloneDemo ? "gagan-summons-demo-v1" : "gagan-summons-v1";
#if UNITY_WEBGL && !UNITY_EDITOR
            ISummonSaveRepository repository = new PlayerPrefsSaveRepository(saveName);
#else
            ISummonSaveRepository repository = new SaveRepository(
                Path.Combine(Application.persistentDataPath, saveName + ".json"));
#endif
            facade = CreateFacade(repository);
            if (facade.LoadError != null) Debug.LogError(facade.LoadError, this);
        }
        private static SummonFacade CreateFacade(ISummonSaveRepository repository)
        {
            return new SummonFacade(repository,
                new SummonWeaponAdapter(() => new PistolWeapon(new WeaponData {
                    weaponName = "Summon bolt", range = 4f, cooldown = 0.75f,
                    magazineSize = 12, reloadTime = 1.5f
                }, 0.75f)));
        }
        // Explicit scene wiring also permits a host to provide its own save service.
        public void ConfigureScene(Transform scenePlayer, ISummonSaveRepository repository)
        {
            EndRun(); player = scenePlayer; facade = CreateFacade(repository);
            standaloneDemo = false; showDemoControls = false;
            playerHealth = null; dead = false;
        }
        public void ConfigureDemo(Transform demoPlayer, Sprite sprite, GameObject prefab)
        { player = demoPlayer; summonSprite = sprite; summonPrefab = prefab; standaloneDemo = true; showDemoControls = true; }

        private void Update()
        {
            // Start order does not matter: discover teammate services after their Awake.
            if (Time.unscaledTime >= bindAt) { BindDating(); bindAt = Time.unscaledTime + 0.25f; }
            if (player == null)
            {
                GameObject candidate = GameObject.FindGameObjectWithTag("Player");
                if (candidate != null) player = candidate.transform;
                else
                {
                    var health = FindAnyObjectByType<PlayerHealthController>();
                    if (health != null) player = health.transform;
                }
            }
            if (player == null) { EndRun(); return; }
            if (started && facade.ActiveSummon == null) EndRun();
            if (playerHealth == null)
            {
                playerHealth = player.GetComponent<PlayerHealthController>();
                // Current gameplay scenes have a tagged player but do not yet
                // attach TL6's public health bridge. Reuse it rather than invent HP rules.
                if (playerHealth == null && !standaloneDemo)
                    playerHealth = player.gameObject.AddComponent<PlayerHealthController>();
                if (playerHealth != null) lastHealth = playerHealth.CurrentHP;
            }
            if (playerHealth != null)
            {
                if (playerHealth.CurrentHP < lastHealth) revengeSeconds = 2f;
                lastHealth = playerHealth.CurrentHP;
                dead = playerHealth.IsDead;
            }
            session = RunSessionRunner.Instance != null ? RunSessionRunner.Instance.Session : null;
            if (session != previousSession || (session != null && session.RunId != runId))
            { EndRun(); previousSession = session; runId = session != null ? session.RunId : System.Guid.Empty; }
            // Existing production scenes do not all contain TL1's runner. In those
            // scenes the presence of a living player is the available run boundary.
            bool active = !dead && dating == null && (standaloneDemo ? demoRunEnabled :
                (session != null ? session.IsRunActive : player.gameObject.activeInHierarchy));
            if (!active) { EndRun(); return; }
            if (!started)
            {
                if (!facade.IsUnlocked(selectedId))
                {
                    string[] unlocked = facade.CaptureProfile().UnlockedIds;
                    if (unlocked.Length == 0) return;
                    System.Array.Sort(unlocked); selectedId = unlocked[0];
                }
                if (!facade.InitializeRun(selectedId, player.position)) return;
                started = true;
                visual = summonPrefab != null ? Instantiate(summonPrefab) : new GameObject();
                visual.name = "Gagan " + selectedId;
                // The Facade owns this instance's model; disable the old orbit-only demo driver.
                var orbitOnly = visual.GetComponent<GaganOrbitController>();
                if (orbitOnly != null) orbitOnly.enabled = false;
                var renderer = visual.GetComponent<SpriteRenderer>();
                if (renderer == null) renderer = visual.AddComponent<SpriteRenderer>();
                Sprite companionArt = Resources.Load<Sprite>("GaganSummons/" + selectedId);
                renderer.sprite = companionArt != null ? companionArt :
                    (summonSprite != null ? summonSprite : CreateCircle());
                renderer.color = companionArt != null ? Color.white :
                    (selectedId == "revenge" ? Color.magenta : Color.cyan);
                renderer.sortingOrder = 10;
                float artSize = Mathf.Max(renderer.sprite.bounds.size.x, renderer.sprite.bounds.size.y);
                visual.transform.localScale = Vector3.one *
                    (companionArt != null ? 0.85f / Mathf.Max(0.01f, artSize) : 0.4f);
            }
            if ((session != null && !session.CurrentState.RunsSimulation) || Time.deltaTime <= 0f) return;
            attackFeedback.Tick(Time.deltaTime);
            if (Time.time >= searchAt)
            {
                enemies = FindObjectsByType<EnemyHealth>();
                searchAt = Time.time + 0.25f;
            }
            EnemyHealth nearest = null;
            float distance = float.PositiveInfinity;
            foreach (EnemyHealth enemy in enemies)
            {
                if (enemy == null || !enemy.isActiveAndEnabled) continue;
                float next = ((Vector2)enemy.transform.position - facade.ActiveSummon.Position).sqrMagnitude;
                if (next < distance) { nearest = enemy; distance = next; }
            }
            Vector3 hitPoint = nearest != null ? nearest.transform.position : Vector3.zero;
            bool hit = facade.UpdateSummons(player.position,
                nearest != null ? new SummonEnemyTarget(nearest) : null,
                revengeSeconds > 0f, Time.deltaTime);
            revengeSeconds = Mathf.Max(0f, revengeSeconds - Time.deltaTime);
            visual.transform.position = new Vector3(facade.ActiveSummon.Position.x,
                facade.ActiveSummon.Position.y, player.position.z);
            if (hit) attackFeedback.ShowShot(visual.transform.position, hitPoint);
        }
        private void BindDating()
        {
            DatingFeature feature = FindAnyObjectByType<DatingFeature>();
            DatingController next = feature != null ? feature.Controller : null;
            if (next == dating) { SaveDating(); return; }
            if (dating != null) { SaveDating(); dating.UnlockEarned -= OnUnlock; }
            dating = next;
            if (dating != null)
                foreach (var demo in FindObjectsByType<PickupBindingDemo>()) demo.ShowDebugControls = false;
            if (dating != null)
            {
                facade.RestoreDatingProgress(dating);
                lastDatingState = dating.CaptureState();
                SaveDating();
                dating.UnlockEarned += OnUnlock;
            }
        }
        private void SaveDating()
        {
            if (dating == null || facade == null) return;
            if (facade.SaveDatingProgress(dating))
            { lastDatingState = dating.CaptureState(); datingSaveWarning = false; }
            else if (!datingSaveWarning)
            { Debug.LogWarning("Dating progress could not be saved; previous profile retained.", this); datingSaveWarning = true; }
        }
        private void OnUnlock(RelationshipUnlock reward)
        {
            string id = reward.Reward == "Summon unlocked: Orbiting Familiar" ? "orbiting" :
                reward.Reward == "Summon unlocked: Hunting Summon" ? "hunting" : null;
            if (facade.SaveDatingProgress(dating, reward, id))
            { lastDatingState = dating.CaptureState(); message = "Relationship reward saved."; }
            else
            {
                if (lastDatingState != null) dating.RestoreState(lastDatingState);
                message = "Save failed; previous relationship progress restored.";
                Debug.LogWarning(message, this);
            }
        }
        public UnlockResult UnlockSummon(string id) => facade.UnlockSummon(id);
        public void SetDemoRunActive(bool active) { demoRunEnabled = active; if (!active) EndRun(); }
        public bool SelectSummon(string id)
        {
            if (!facade.IsUnlocked(id)) return false;
            EndRun(); selectedId = id; return true;
        }
        public bool ResetProfile()
        {
            if (!facade.ResetProfile()) return false;
            EndRun();
            if (dating != null)
            {
                var defaults = new System.Collections.Generic.Dictionary<string, RelationshipSnapshot>();
                foreach (var suitor in dating.GetSuitors())
                    defaults.Add(suitor.Id, new RelationshipSnapshot(0, (RelationshipStage)0, 0));
                dating.RestoreState(defaults); lastDatingState = defaults;
                DatingFeature.ClearCarryOver();
            }
            return true;
        }
        public void EndRun()
        {
            facade?.EndRun(); started = false;
            if (attackFeedback != null) attackFeedback.Clear();
            if (visual != null) { visual.SetActive(false); Destroy(visual); visual = null; }
        }
        private void OnDisable() { SaveDating(); EndRun(); }
        private void OnDestroy()
        {
            SaveDating(); EndRun(); if (dating != null) dating.UnlockEarned -= OnUnlock;
            if (generatedSprite != null) Destroy(generatedSprite);
            if (generatedTexture != null) Destroy(generatedTexture);
        }
        private Sprite CreateCircle()
        {
            if (generatedSprite != null) return generatedSprite;
            generatedTexture = new Texture2D(16, 16);
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
                generatedTexture.SetPixel(x, y, Vector2.Distance(new Vector2(x, y), new Vector2(7.5f, 7.5f)) < 7.5f ? Color.white : Color.clear);
            generatedTexture.Apply();
            generatedSprite = Sprite.Create(generatedTexture, new Rect(0, 0, 16, 16), Vector2.one * 0.5f, 16);
            return generatedSprite;
        }
        // Set by the HUD (BuildGlue.SummonToggleHud) to replace the IMGUI companion buttons.
        public static bool HideSelectorPanel;

        private void OnGUI()
        {
            if (!showDemoControls)
            {
                if (HideSelectorPanel) return;
                if (player == null || facade == null || dead || Time.timeScale <= 0f) return;
                string[] unlocked = facade.CaptureProfile().UnlockedIds;
                if (unlocked.Length == 0) return;
                System.Array.Sort(unlocked);
                GUILayout.BeginArea(new Rect(Screen.width - 190, Screen.height - 190, 175, 175), GUI.skin.box);
                GUILayout.Label("Companion: " + selectedId);
                foreach (string id in unlocked)
                    if (GUILayout.Button(id)) SelectSummon(id);
                GUILayout.EndArea();
                return;
            }
            GUILayout.BeginArea(new Rect(15, 15, 280, 390), GUI.skin.box);
            GUILayout.Label("SUMMON SYSTEM — demo controls");
            GUILayout.Label("Save: " + Application.persistentDataPath);
            foreach (string id in new[] { "orbiting", "hunting", "totem", "revenge" })
            {
                if (GUILayout.Button("Unlock " + id)) message = facade.UnlockSummon(id).ToString();
                if (facade.IsUnlocked(id) && GUILayout.Button("Use " + id))
                { EndRun(); selectedId = id; }
            }
            if (GUILayout.Button("Trigger revenge (demo)")) revengeSeconds = 2f;
            if (GUILayout.Button("Stop / Start demo run")) SetDemoRunActive(!demoRunEnabled);
            GUILayout.Label(message);
            GUILayout.EndArea();
        }
    }
}
