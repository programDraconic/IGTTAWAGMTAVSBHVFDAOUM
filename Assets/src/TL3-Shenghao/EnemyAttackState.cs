
// Created by ChatGPT for the Shrimp Game project.

using UnityEngine;

public class EnemyAttackState : EnemyState
{
    public EnemyAttackState(EnemyController enemy)
        : base(enemy)
    {
    }

    public override void Enter()
    {
        enemy.StopMoving();

        Debug.Log(
            "[Normal Enemy] Entered attack state.",
            enemy
        );
    }

    public override void Tick()
    {
        // Return to chasing if the player escapes.
        if (!enemy.HasTarget ||
            !enemy.IsTargetInAttackRange())
        {
            enemy.ChangeState(
                new EnemyChaseState(enemy)
            );

            return;
        }

        // Stop moving and attempt to attack.
        enemy.StopMoving();

        enemy.TryAttackTarget();
    }

    public override void FixedTick()
    {
        enemy.StopMoving();
    }

    public override void Exit()
    {
        enemy.StopMoving();
    }
}
