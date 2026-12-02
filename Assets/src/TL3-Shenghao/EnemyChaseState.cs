
// Created by ChatGPT for the Shrimp Game project.

public class EnemyChaseState : EnemyState
{
    public EnemyChaseState(EnemyController enemy)
        : base(enemy)
    {
    }

    public override void Enter()
    {
    }

    public override void Tick()
    {
        if (!enemy.HasTarget)
        {
            enemy.StopMoving();
            return;
        }

        // Player is close enough to attack.
        if (enemy.IsTargetInAttackRange())
        {
            enemy.StopMoving();

            enemy.ChangeState(
                new EnemyAttackState(enemy)
            );

            return;
        }
    }

    public override void FixedTick()
    {
        if (!enemy.HasTarget)
        {
            enemy.StopMoving();
            return;
        }

        if (enemy.IsTargetInAttackRange())
        {
            enemy.StopMoving();
            return;
        }

        // Continue chasing the player.
        enemy.MoveTowardsTarget();
    }

    public override void Exit()
    {
        enemy.StopMoving();
    }
}
