using UnityEngine;

namespace BuildGlue
{
    // Enemies get tougher after every finished round (one GameplayLoop + its date).
    //
    // Growth per round depends on the difficulty chosen on the menu (x = Easy, y = Medium, z = Hard):
    //   speed  +10% / +20% / +30%      HP  +30% / +40% / +50%      enemy pool  +10% / +15% / +20%
    // Rounds stack multiplicatively, then a SOFT LIMIT bends the curve so it never runs away:
    // growth is almost linear at first and flattens towards "Max Bonus" (it never quite reaches it).
    //
    // Example on Hard (Max Bonus 50% speed, 150% HP, 80% pool):
    //   round 1  speed x1.19  HP x1.38  pool x1.16      round 4  speed x1.39  HP x2.10  pool x1.46
    // Round 0 (the first fight) is always unchanged.
    [System.Serializable]
    public class RoundScaling
    {
        public bool enabled = true;

        [Header("Growth per completed round  (x = Easy, y = Medium, z = Hard)")]
        public Vector3 speedPerRound = new Vector3(0.10f, 0.20f, 0.30f);
        public Vector3 hpPerRound = new Vector3(0.30f, 0.40f, 0.50f);
        public Vector3 poolPerRound = new Vector3(0.10f, 0.15f, 0.20f);

        [Header("Soft limit: the bonus flattens towards these (0.5 = never more than about +50%)")]
        [Min(0.01f)] public float maxSpeedBonus = 0.5f;
        [Min(0.01f)] public float maxHpBonus = 1.5f;
        [Min(0.01f)] public float maxPoolBonus = 0.8f;

        public struct Result
        {
            public int rounds;
            public float speed, hp, pool;
        }

        // Reads the finished-round count and the difficulty from the run data.
        public Result Evaluate()
        {
            Result r = new Result { rounds = 0, speed = 1f, hp = 1f, pool = 1f };
            RunSessionRunner runner = RunSessionRunner.Instance;
            if (!enabled || runner == null || runner.Session == null) return r;

            RunProgressData progress = runner.Session.Data.Get<RunProgressData>();
            r.rounds = Mathf.Max(0, progress.datesPassed + progress.datesFailed);
            int d = Mathf.Clamp((int)progress.difficulty, 0, 2);

            r.speed = 1f + Soft(Mathf.Pow(1f + Pick(speedPerRound, d), r.rounds) - 1f, maxSpeedBonus);
            r.hp = 1f + Soft(Mathf.Pow(1f + Pick(hpPerRound, d), r.rounds) - 1f, maxHpBonus);
            r.pool = 1f + Soft(Mathf.Pow(1f + Pick(poolPerRound, d), r.rounds) - 1f, maxPoolBonus);
            return r;
        }

        private static float Pick(Vector3 v, int difficulty)
        {
            return Mathf.Max(0f, difficulty == 0 ? v.x : difficulty == 1 ? v.y : v.z);
        }

        // x / (1 + x / max): about x for small x, and approaches max for large x.
        private static float Soft(float x, float max)
        {
            return x <= 0f ? 0f : x / (1f + x / max);
        }
    }
}
