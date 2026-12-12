public static class EnemyAIReward
{
    public static float Calculate(
        int previousPlayerHealth,
        int currentPlayerHealth,
        int previousEnemyHealth,
        int currentEnemyHealth,
        bool playerDead,
        bool enemyDead)
    {
        float reward = 0f;

        // Oyuncuya verilen hasar.
        int damageToPlayer =
            previousPlayerHealth - currentPlayerHealth;

        reward += damageToPlayer * 1f;

        // Enemy'nin aldığı hasar.
        int damageToEnemy =
            previousEnemyHealth - currentEnemyHealth;

        reward -= damageToEnemy * 1f;

        // Episode sonuçları.
        if (playerDead)
            reward += 10f;

        if (enemyDead)
            reward -= 10f;

        return reward;
    }
}
