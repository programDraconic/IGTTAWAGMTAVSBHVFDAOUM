using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace BuildGlue
{
    // Spawns enemies at authored spawn points, using a fixed count or buying them from the stage's enemy pool
    // (RunProgressData.enemySpawnPool, set by the flow from the menu difficulty and the step multiplier).
    // When the pool is spent and every spawned enemy is dead, the area is cleared: the exit object is
    // switched on (put a StageExitTrigger on it) and onCleared fires.
    //
    // Based on TL3's MonsterSpawner. Spawning only happens while the run is actually playing
    // (not during the 3-2-1 countdown, not while paused).
    public class PoolEnemySpawner : MonoBehaviour
    {
        [System.Serializable]
        public class EnemyEntry
        {
            public EnemyHealth prefab;
            [Min(1)] public int cost = 10;
            [Min(0f)] public float weight = 1f;
        }

        [Header("Scene")]
        [SerializeField] private Transform player;           // found by the "Player" tag when empty
        [SerializeField] private Transform[] spawnPoints;

        [Header("Enemies bought from the pool")]
        [SerializeField] private EnemyEntry[] enemyTypes;
        [SerializeField] private EnemyTuning tuning = new EnemyTuning();

        [Header("Fixed enemy count (per room)")]
        [SerializeField] private bool useFixedEnemyCount = true;
        [SerializeField, Min(1)] private int mediumEnemyCount = 30;
        [SerializeField, Min(1)] private int hardEnemyCount = 100;

        [Header("Gets harder every finished round")]
        [SerializeField] private RoundScaling roundScaling = new RoundScaling();

        [Header("Pacing")]
        [SerializeField, Min(0.1f)] private float spawnInterval = 1.5f;
        [SerializeField, Min(1)] private int maxAlive = 12;
        [SerializeField, Min(0)] private int initialSpawnCount = 3;
        [SerializeField, Min(0f)] private float minDistanceFromPlayer = 5f;

        [Header("Enemy behaviour")]
        [SerializeField] private bool wallSliding = true;       // GlueEnemySteering on each spawned enemy
        [SerializeField] private bool scaleSpeedByCamera = true;
        [SerializeField, Min(0.1f)] private float offscreenSpeedMultiplier = 3f;    // x enemy speed while off camera
        [SerializeField, Min(0.1f)] private float onscreenSpeedMultiplier = 1.5f;   // x enemy speed while on camera
        [SerializeField] private bool showIndicators = true;    // edge arrows + enemies-left counter

        [Header("When the area is cleared")]
        [SerializeField] private GameObject exitObject;       // leave inactive in the scene
        [SerializeField] private UnityEvent onCleared = new UnityEvent();

        [Header("Fallback when the scene runs without RuntimeEnvironment")]
        [SerializeField, Min(0)] private int fallbackPool = 1260;

        private readonly List<EnemyHealth> alive = new List<EnemyHealth>();
        private int remainingPool;
        private int targetEnemyCount;
        private bool fixedCountActive;
        private RoundScaling.Result growth = new RoundScaling.Result { speed = 1f, hp = 1f, pool = 1f };
        private int cheapestCost;
        private int spawnedTotal;
        private readonly Dictionary<EnemyEntry, int> spawnedByType = new Dictionary<EnemyEntry, int>();
        private float timer;
        private float waitedForSpawn;
        private bool initialDone;
        private bool poolRead;
        private bool warned;

        public bool Cleared { get; private set; }
        public IReadOnlyList<EnemyHealth> Alive { get { return alive; } }
        public GameObject ExitObject { get { return exitObject; } }
        public int PoolRemaining { get { return remainingPool; } }
        public int SpawnedTotal { get { return spawnedTotal; } }

        // Fixed mode counts actual living enemies plus the exact unspawned quota.
        // Legacy point mode retains the original estimate.
        public int RemainingEnemies
        {
            get
            {
                int living = 0;
                foreach (EnemyHealth enemy in alive)
                    if (enemy != null && !enemy.IsDead) living++;

                if (poolRead ? fixedCountActive : useFixedEnemyCount)
                {
                    int target = poolRead ? targetEnemyCount : ReadFixedEnemyCount();
                    return living + Mathf.Max(0, target - spawnedTotal);
                }

                int unspawned = cheapestCost > 0 && cheapestCost != int.MaxValue ? remainingPool / cheapestCost : 0;
                return living + unspawned;
            }
        }

        private void Start()
        {
            if (exitObject != null) exitObject.SetActive(false);
            cheapestCost = CheapestCost();
            if (cheapestCost == int.MaxValue)
            {
                Debug.LogError("PoolEnemySpawner: configure at least one valid enemy type.", this);
                enabled = false;
                return;
            }
            if (showIndicators && GetComponent<EnemyDirectionArrows>() == null)
                gameObject.AddComponent<EnemyDirectionArrows>();
        }

        private void Update()
        {
            if (Cleared) return;
            if (!SimulationRunning()) return;

            if (player == null)
            {
                GameObject found = GameObject.FindGameObjectWithTag("Player");
                if (found != null) player = found.transform;
            }
            if (player == null || !player.gameObject.activeInHierarchy) return;

            if (!poolRead)
            {
                growth = roundScaling != null ? roundScaling.Evaluate() : growth;
                fixedCountActive = useFixedEnemyCount;
                if (fixedCountActive)
                {
                    targetEnemyCount = ReadFixedEnemyCount();
                    remainingPool = 0; // points are not consumed in fixed-count mode
                    Debug.Log("PoolEnemySpawner: fixed count of " + targetEnemyCount +
                              " enemies for this room; max alive " + maxAlive + ".", this);
                }
                else
                {
                    remainingPool = Mathf.RoundToInt(ReadPool() * growth.pool);
                    Debug.Log("PoolEnemySpawner: pool of " + remainingPool + " points for this stage.", this);
                }
                poolRead = true;
            }

            alive.RemoveAll(e => e == null || e.IsDead);

            if (!initialDone)
            {
                initialDone = true;
                for (int i = 0; i < initialSpawnCount; i++)
                    if (!TrySpawn()) break;
            }

            timer += Time.deltaTime;
            if (timer >= spawnInterval)
            {
                timer = 0f;
                TrySpawn();
            }

            if (spawnedTotal == 0 && HasUnspawnedEnemies())
            {
                waitedForSpawn += Time.deltaTime;
                if (!warned && waitedForSpawn > 5f)
                {
                    warned = true;
                    Debug.LogWarning("PoolEnemySpawner: nothing has spawned after 5s. Check the enemy prefab, " +
                                     "the spawn points, and that they are far enough from walls and the player.", this);
                }
            }

            if (!HasUnspawnedEnemies() && alive.Count == 0) Clear();
        }

        private void Clear()
        {
            Cleared = true;
            if (exitObject != null) exitObject.SetActive(true);
            onCleared.Invoke();
            Debug.Log("PoolEnemySpawner: area cleared.", this);
        }

        public static bool SimulationRunning()
        {
            RunSessionRunner runner = RunSessionRunner.Instance;
            if (runner == null || runner.Session == null) return true;   // scene run on its own
            return runner.Session.IsRunActive &&
                   runner.Session.CurrentState != null &&
                   runner.Session.CurrentState.RunsSimulation;
        }

        private int ReadFixedEnemyCount()
        {
            RunSessionRunner runner = RunSessionRunner.Instance;
            if (runner != null && runner.Session != null && runner.Session.IsRunActive)
            {
                Difficulty difficulty = runner.Session.Data.Get<RunProgressData>().difficulty;
                if (difficulty == Difficulty.Hard) return Mathf.Max(1, hardEnemyCount);
            }
            // Medium, legacy Easy, and direct scene testing use Medium.
            return Mathf.Max(1, mediumEnemyCount);
        }

        private bool HasUnspawnedEnemies()
        {
            return fixedCountActive ? spawnedTotal < targetEnemyCount : remainingPool >= cheapestCost;
        }

        private int ReadPool()
        {
            RunSessionRunner runner = RunSessionRunner.Instance;
            if (runner != null && runner.Session != null && runner.Session.IsRunActive)
                return runner.Session.Data.Get<RunProgressData>().enemySpawnPool;
            return fallbackPool;
        }

        private int CheapestCost()
        {
            int cheapest = int.MaxValue;
            if (enemyTypes != null)
                foreach (EnemyEntry entry in enemyTypes)
                    if (entry != null && entry.prefab != null && entry.weight > 0f && entry.cost > 0) cheapest = Mathf.Min(cheapest, entry.cost);
            return cheapest;
        }

        private bool TrySpawn()
        {
            if (alive.Count >= maxAlive || !HasUnspawnedEnemies()) return false;

            EnemyEntry entry = PickAffordable();
            if (entry == null) return false;

            Transform point = ChoosePoint(entry.prefab);
            if (point == null) return false;

            EnemyHealth enemy = Instantiate(entry.prefab, point.position, point.rotation);
            // Only moving enemies need the chase controller and movement helpers.
            EnemyController controller = enemy.GetComponent<EnemyController>();
            SniperAttack sniper = enemy.GetComponent<SniperAttack>();
            if (sniper != null)
                sniper.player = player;
            else if (controller != null)
            {
                controller.SetTarget(player);
                GlueEnemyTuning.Apply(enemy.gameObject, tuning, 1f, growth.speed);
                if (scaleSpeedByCamera)
                {
                    GlueEnemySpeedScaler scaler = enemy.GetComponent<GlueEnemySpeedScaler>();
                    if (scaler == null) scaler = enemy.gameObject.AddComponent<GlueEnemySpeedScaler>();
                    scaler.Configure(offscreenSpeedMultiplier, onscreenSpeedMultiplier);
                }
                if (wallSliding && enemy.GetComponent<GlueEnemySteering>() == null)
                    enemy.gameObject.AddComponent<GlueEnemySteering>();
            }

            alive.Add(enemy);
            if (!fixedCountActive) remainingPool -= entry.cost;
            spawnedTotal++;
            spawnedByType.TryGetValue(entry, out int count);
            spawnedByType[entry] = count + 1;
            return true;
        }

        private EnemyEntry PickAffordable()
        {
            if (enemyTypes == null) return null;

            // Weighted fair scheduling: choose the type with the lowest
            // normalized spawn count. Randomness only breaks ties.
            EnemyEntry chosen = null;
            float best = float.PositiveInfinity;
            int ties = 0;
            foreach (EnemyEntry entry in enemyTypes)
            {
                if (!Affordable(entry)) continue;
                spawnedByType.TryGetValue(entry, out int count);
                float score = (count + 1f) / entry.weight;
                if (score < best - 0.00001f)
                {
                    chosen = entry;
                    best = score;
                    ties = 1;
                }
                else if (Mathf.Abs(score - best) <= 0.00001f)
                {
                    ties++;
                    if (Random.Range(0, ties) == 0) chosen = entry;
                }
            }
            return chosen;
        }

        private bool Affordable(EnemyEntry entry)
        {
            return entry != null && entry.prefab != null && entry.weight > 0f && entry.cost > 0 && (fixedCountActive || entry.cost <= remainingPool);
        }

        private Transform ChoosePoint(EnemyHealth prefab)
        {
            if (spawnPoints == null) return null;

            Transform chosen = null;
            int eligible = 0;
            float minSqr = minDistanceFromPlayer * minDistanceFromPlayer;
            bool moving = prefab.GetComponent<EnemyController>() != null && prefab.GetComponent<SniperAttack>() == null;
            float worstCaseSize = moving && tuning != null ? Mathf.Max(tuning.sizeRange.x, tuning.sizeRange.y) : 1f;

            foreach (Transform point in spawnPoints)
            {
                if (point == null) continue;
                if (((Vector2)point.position - (Vector2)player.position).sqrMagnitude < minSqr) continue;
                if (!GlueSpawnSafety.IsClear(prefab, point, worstCaseSize)) continue;

                eligible++;
                if (Random.Range(0, eligible) == 0) chosen = point;   // equal chance for every eligible point
            }
            return chosen;
        }
    }
}
