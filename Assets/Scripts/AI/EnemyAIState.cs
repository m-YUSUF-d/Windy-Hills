using UnityEngine;

public static class EnemyAIState
{
    public const int ObservationSize = 15;

    public static float[] Create(
        Transform enemy,
        Transform player,
        Rigidbody2D enemyRb,
        Rigidbody2D playerRb,
        int enemyHealth,
        int enemyMaxHealth,
        int playerHealth,
        int playerMaxHealth,
        float detectionRange,
        float maxEnemySpeed,
        float maxPlayerSpeed,
        float maxJumpSpeed,
        bool playerGrounded,
        int enemyFacingDirection,
        bool projectileReady,
        bool slamReady,
        bool dashReady,
        bool playerAttacking,
        float arenaCenterX,
        float arenaHalfWidth = 10f)
    {
        float[] state = new float[ObservationSize];

        Vector2 difference = player.position - enemy.position;

        // 0: Signed horizontal distance (-1 left .. +1 right)
        state[0] = Mathf.Clamp(
            difference.x / detectionRange,
            -1f, 1f
        );

        // 1: Signed vertical distance
        state[1] = Mathf.Clamp(
            difference.y / 5f,
            -1f, 1f
        );

        // 2-3: Player velocity
        state[2] = Mathf.Clamp(
            playerRb.linearVelocity.x / maxPlayerSpeed,
            -1f, 1f
        );

        state[3] = Mathf.Clamp(
            playerRb.linearVelocity.y / maxJumpSpeed,
            -1f, 1f
        );

        // 4-5: Enemy velocity
        state[4] = Mathf.Clamp(
            enemyRb.linearVelocity.x / maxEnemySpeed,
            -1f, 1f
        );

        state[5] = Mathf.Clamp(
            enemyRb.linearVelocity.y / maxJumpSpeed,
            -1f, 1f
        );

        // 6-7: Normalized healths
        state[6] = playerMaxHealth > 0
            ? (float)playerHealth / playerMaxHealth
            : 0f;

        state[7] = enemyMaxHealth > 0
            ? (float)enemyHealth / enemyMaxHealth
            : 0f;

        // 8-9: Grounded & Facing
        state[8] = playerGrounded ? 1f : 0f;
        state[9] = enemyFacingDirection;

        // 10-12: Attack cooldown readiness (1 = ready, 0 = on cooldown)
        state[10] = projectileReady ? 1f : 0f;
        state[11] = slamReady ? 1f : 0f;
        state[12] = dashReady ? 1f : 0f;

        // 13: Whether player is currently attacking
        state[13] = playerAttacking ? 1f : 0f;

        // 14: Enemy position within arena (-1 left wall .. +1 right wall)
        float localX = enemy.position.x - arenaCenterX;
        state[14] = Mathf.Clamp(localX / Mathf.Max(1f, arenaHalfWidth), -1f, 1f);

        return state;
    }
}
