using UnityEngine;
using UnityEngine.SceneManagement;

namespace WindyHills.Systems
{
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private string arenaSceneName = "Arena";

        public void StartUntrained()
        {
            GameSessionConfig.SelectedMode = AITrainingMode.Untrained;
            LoadArena();
        }

        public void StartPretrained()
        {
            GameSessionConfig.SelectedMode = AITrainingMode.Pretrained;
            LoadArena();
        }

        public void QuitGame()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        private void LoadArena()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(arenaSceneName);
        }
    }
}