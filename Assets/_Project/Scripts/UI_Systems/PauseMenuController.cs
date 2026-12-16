using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace WindyHills.Systems
{
    public class PauseMenuController : MonoBehaviour
    {
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        public bool IsPaused { get; private set; }

        private void Start()
        {
            SetPauseState(false);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                SetPauseState(!IsPaused);
            }
        }

        public void Resume()
        {
            SetPauseState(false);
        }

        public void RestartArena()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void ReturnToMainMenu()
        {
            FastBossTrainer fastTrainer = FindFirstObjectByType<FastBossTrainer>();
            if (fastTrainer != null)
                fastTrainer.SetFastTraining(false);

            EnemyDQNTrainer dqnTrainer = FindFirstObjectByType<EnemyDQNTrainer>();
            if (dqnTrainer != null)
                dqnTrainer.SaveModelNow();

            Time.timeScale = 1f;
            SceneManager.LoadScene(mainMenuSceneName);
        }

        private void SetPauseState(bool paused)
        {
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;

            if (pausePanel != null)
                pausePanel.SetActive(paused);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }
    }
}