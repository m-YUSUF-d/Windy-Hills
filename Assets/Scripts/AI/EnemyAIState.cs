using UnityEngine;

public static class EnemyAIState
{
    public const int ObservationSize = 10;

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
        int enemyFacingDirection)
    {
        float[] state = new float[ObservationSize];

        Vector2 difference = player.position - enemy.position;

        state[0] = Mathf.Clamp(
            Mathf.Abs(difference.x) / detectionRange,
            0f, 1f
        );

        state[1] = Mathf.Clamp(
            difference.y / 5f,
            -1f, 1f
        );

        state[2] = Mathf.Clamp(
            playerRb.linearVelocity.x / maxPlayerSpeed,
            -1f, 1f
        );

        state[3] = Mathf.Clamp(
            playerRb.linearVelocity.y / maxJumpSpeed,
            -1f, 1f
        );

        state[4] = Mathf.Clamp(
            enemyRb.linearVelocity.x / maxEnemySpeed,
            -1f, 1f
        );

        state[5] = Mathf.Clamp(
            enemyRb.linearVelocity.y / maxJumpSpeed,
            -1f, 1f
        );

        state[6] = playerMaxHealth > 0
            ? (float)playerHealth / playerMaxHealth
            : 0f;

        state[7] = enemyMaxHealth > 0
            ? (float)enemyHealth / enemyMaxHealth
            : 0f;

        state[8] = playerGrounded ? 1f : 0f;

        state[9] = enemyFacingDirection;

        return state;
    }
}
