using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace BuildGlue
{
    // Spawns enemies at authored spawn points, "buying" them from the stage's enemy pool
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
            public EnemyController prefab;
            [Min(1)] public int cost = 10;
            [Min(0f)] public float weight = 1f;
        }

        [Header("Scene")]
        [SerializeField] private Transform player;           // found by the "Player" tag when empty
        [SerializeField] private Transform[] spawnPoints;

        [Header("Enemies bought from the pool")]
        [SerializeField] private EnemyEntry[] enemyTypes;
        [SerializeField] private EnemyTuning tuning = new EnemyTuning();

        [Header("Gets harder every finished round")]
        [SerializeField] private RoundScaling roundScaling = new RoundScaling();

        [Header("Pacing")]
        [SerializeField, Min(0.1f)] private float spawnInterval = 1.5f;
        [SerializeField, Min(1)] private int maxAlive = 12;
        [SerializeField, Min(0)] private int initialSpawnCount = 3;
        [SerializeField, Min(0f)] private float minDistanceFromPlayer = 4f;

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
        [SerializeField, Min(0)] private int fallbackPool = 200;

        private readonly List<EnemyController> alive = new List<EnemyController>();
        private int remainingPool;
        private RoundScaling.Result growth = new RoundScaling.Result { speed = 1f, hp = 1f, pool = 1f };
        private int cheapestCost;
        private int spawnedTotal;
        private float timer;
        private float waitedForSpawn;
        private bool initialDone;
        private bool poolRead;
        private bool warned;

        public bool Cleared { get; private set; }
        public IReadOnlyList<EnemyController> Alive { get { return alive; } }
        public GameObject ExitObject { get { return exitObject; } }
        public int PoolRemaining { get { return remainingPool; } }
        public int SpawnedTotal { get { return spawnedTotal; } }

        // Alive enemies plus the ones the pool can still buy (an estimate when costs differ).
        public int RemainingEnemies
        {
            get
            {
                int unspawned = cheapestCost > 0 ? remainingPool / cheapestCost : 0;
                return alive.Count + unspawned;
            }
        }

        private void Start()
        {
            if (exitObject != null) exitObject.SetActive(false);
            cheapestCost = CheapestCost();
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
                remainingPool = Mathf.RoundToInt(ReadPool() * growth.pool);
                poolRead = true;
                Debug.Log("PoolEnemySpawner: pool of " + remainingPool + " points for this stage (round " + growth.rounds +
                          ": speed x" + growth.speed.ToString("0.00") + ", HP x" + growth.hp.ToString("0.00") +
                          ", pool x" + growth.pool.ToString("0.00") + ").", this);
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

            if (spawnedTotal == 0 && remainingPool >= cheapestCost)
            {
                waitedForSpawn += Time.deltaTime;
                if (!warned && waitedForSpawn > 5f)
                {
                    warned = true;
                    Debug.LogWarning("PoolEnemySpawner: nothing has spawned after 5s. Check the enemy prefab, " +
                                     "the spawn points, and that they are far enough from walls and the player.", this);
                }
            }

            if (remainingPool < cheapestCost && alive.Count == 0) Clear();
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

        private int ReadPool()
        {
            RunSessionRunner runner = RunSessionRunner.Instance;
            if (runner != null && runner.Session != null)
                return runner.Session.Data.Get<RunProgressData>().enemySpawnPool;
            return fallbackPool;
        }

        private int CheapestCost()
        {
            int cheapest = int.MaxValue;
            if (enemyTypes != null)
                foreach (EnemyEntry entry in enemyTypes)
                    if (entry != null && entry.prefab != null) cheapest = Mathf.Min(cheapest, entry.cost);
            return cheapest == int.MaxValue ? 0 : cheapest;
        }

        private bool TrySpawn()
        {
            if (alive.Count >= maxAlive) return false;

            EnemyEntry entry = PickAffordable();
            if (entry == null) return false;

            Transform point = ChoosePoint(entry.prefab);
            if (point == null) return false;

            EnemyController enemy = Instantiate(entry.prefab, point.position, point.rotation);
            enemy.SetTarget(player);
            GlueEnemyTuning.Apply(enemy.gameObject, tuning, growth.hp, growth.speed);
            if (scaleSpeedByCamera)
            {
                GlueEnemySpeedScaler scaler = enemy.gameObject.AddComponent<GlueEnemySpeedScaler>();
                scaler.Configure(offscreenSpeedMultiplier, onscreenSpeedMultiplier);
            }
            if (wallSliding && enemy.GetComponent<GlueEnemySteering>() == null)
                enemy.gameObject.AddComponent<GlueEnemySteering>();

            alive.Add(enemy);
            remainingPool -= entry.cost;
            spawnedTotal++;
            return true;
        }

        private EnemyEntry PickAffordable()
        {
            if (enemyTypes == null) return null;

            float total = 0f;
            foreach (EnemyEntry entry in enemyTypes)
                if (Affordable(entry)) total += entry.weight;
            if (total <= 0f) return null;

            float roll = Random.value * total;
            foreach (EnemyEntry entry in enemyTypes)
            {
                if (!Affordable(entry)) continue;
                roll -= entry.weight;
                if (roll <= 0f) return entry;
            }
            return null;
        }

        private bool Affordable(EnemyEntry entry)
        {
            return entry != null && entry.prefab != null && entry.weight > 0f && entry.cost <= remainingPool;
        }

        private Transform ChoosePoint(EnemyController prefab)
        {
            if (spawnPoints == null) return null;

            Transform chosen = null;
            int eligible = 0;
            float minSqr = minDistanceFromPlayer * minDistanceFromPlayer;
            float worstCaseSize = tuning != null ? Mathf.Max(tuning.sizeRange.x, tuning.sizeRange.y) : 1f;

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
