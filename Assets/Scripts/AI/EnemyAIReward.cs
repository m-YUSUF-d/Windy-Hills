
using UnityEngine;

public static class EnemyAIReward
{
    // Reward weights
    private const float PlayerDamageWeight = 2f;
    private const float EnemyDamagePenaltyWeight = 1f;

    private const float SuccessfulHitBonus = 0.25f;

    private const float PlayerDeathReward = 8f;
    private const float EnemyDeathPenalty = 8f;

    // Distance reward
    private const float DistanceRewardScale = 0.1f;
    private const float MaxDistanceReward = 0.1f;

    public static float Calculate(
        int previousPlayerHealth,
        int currentPlayerHealth,
        int maxPlayerHealth,
        int previousEnemyHealth,
        int currentEnemyHealth,
        int maxEnemyHealth,
        bool playerDead,
        bool enemyDead,
        float previousDistance = 0f,
        float currentDistance = 0f,
        float preferredAttackDistance = 2f)
    {
        float reward = 0f;

        // 1. Player'a verilen hasar.
        int damageToPlayer = Mathf.Max(
            0,
            previousPlayerHealth - currentPlayerHealth
        );

        float normalizedPlayerDamage =
            damageToPlayer / (float)Mathf.Max(1, maxPlayerHealth);

        reward += normalizedPlayerDamage * PlayerDamageWeight;

        // Başarılı saldırıya ilave ödül.
        if (damageToPlayer > 0)
            reward += SuccessfulHitBonus;

        // 2. Enemy'nin aldığı hasar.
        int damageToEnemy = Mathf.Max(
            0,
            previousEnemyHealth - currentEnemyHealth
        );

        float normalizedEnemyDamage =
            damageToEnemy / (float)Mathf.Max(1, maxEnemyHealth);

        reward -= normalizedEnemyDamage * EnemyDamagePenaltyWeight;

        // 3. Player'a yaklaşma ödülü.
        // Sadece hedeflenen saldırı mesafesinin dışındayken yaklaşmayı ödüllendir.
        if (previousDistance > 0f && currentDistance > 0f)
        {
            float previousError = Mathf.Max(
                0f,
                previousDistance - preferredAttackDistance
            );

            float currentError = Mathf.Max(
                0f,
                currentDistance - preferredAttackDistance
            );

            float progress = previousError - currentError;

            float distanceReward = Mathf.Clamp(
                progress * DistanceRewardScale,
                -MaxDistanceReward,
                MaxDistanceReward
            );

            reward += distanceReward;
        }

        // 4. Episode sonucu.
        if (playerDead && !enemyDead)
        {
            reward += PlayerDeathReward;
        }
        else if (enemyDead && !playerDead)
        {
            reward -= EnemyDeathPenalty;
        }

        return reward;
    }
}
