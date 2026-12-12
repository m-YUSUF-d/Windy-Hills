using System;
using UnityEngine;

public class CombatManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private EnemyHealth bossHealth;

    public GameState CurrentGameState { get; private set; }
        = GameState.Playing;

    public event Action<GameState> GameStateChanged;

    private void Awake()
    {
        if (playerHealth == null || bossHealth == null)
        {
            Debug.LogError(
                "CombatManager: PlayerHealth or BossHealth is missing!"
            );

            enabled = false;
            return;
        }

        if (playerHealth.IsDead)
        {
            CurrentGameState = GameState.Defeat;
        }
        else if (bossHealth.IsDead)
        {
            CurrentGameState = GameState.Victory;
        }
    }

    private void OnEnable()
    {
        if (playerHealth != null)
            playerHealth.Died += OnPlayerDied;

        if (bossHealth != null)
            bossHealth.Died += OnBossDied;
    }

    private void OnDisable()
    {
        if (playerHealth != null)
            playerHealth.Died -= OnPlayerDied;

        if (bossHealth != null)
            bossHealth.Died -= OnBossDied;
    }

    private void Start()
    {
        if (CurrentGameState != GameState.Playing)
        {
            GameStateChanged?.Invoke(CurrentGameState);
            StopCombat();
        }
    }

    private void OnPlayerDied()
    {
        if (CurrentGameState != GameState.Playing)
            return;

        SetGameState(GameState.Defeat);
    }

    private void OnBossDied()
    {
        if (CurrentGameState != GameState.Playing)
            return;

        SetGameState(GameState.Victory);
    }

    private void SetGameState(GameState newState)
    {
        if (CurrentGameState != GameState.Playing)
            return;

        CurrentGameState = newState;

        Debug.Log("Game State: " + CurrentGameState);

        GameStateChanged?.Invoke(CurrentGameState);

        StopCombat();
    }

    private void StopCombat()
    {
        Time.timeScale = 0f;
    }

    public void RestartCombat()
    {
        Time.timeScale = 1f;

        UnityEngine.SceneManagement.SceneManager
            .LoadScene(
                UnityEngine.SceneManagement.SceneManager
                    .GetActiveScene().buildIndex
            );
    }
}
