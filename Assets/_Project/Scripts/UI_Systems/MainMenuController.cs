using UnityEngine;
using UnityEngine.SceneManagement;

namespace WindyHills.Systems
{
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private string arenaSceneName = "Arena";

        [Header("Paralel Eğitim Ayarları")]
        [SerializeField, Range(1, 64)] private int parallelArenaCount = 16;
        [SerializeField, Range(1f, 50f)] private float trainingTimeScale = 15f;
        [SerializeField] private bool showTrainingControlsOnMenu = true;

        private void Awake()
        {
            if (GameSessionConfig.ParallelArenaCount > 0)
                parallelArenaCount = Mathf.Clamp(GameSessionConfig.ParallelArenaCount, 1, 64);

            if (GameSessionConfig.TrainingTimeScale > 0f)
                trainingTimeScale = Mathf.Clamp(GameSessionConfig.TrainingTimeScale, 1f, 50f);
        }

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

        public void StartFastParallelTraining()
        {
            GameSessionConfig.SelectedMode = AITrainingMode.FastParallelTraining;
            GameSessionConfig.ParallelArenaCount = parallelArenaCount;
            GameSessionConfig.TrainingTimeScale = trainingTimeScale;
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
            GameSessionConfig.HasStartedFromMenu = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(arenaSceneName);
        }

        private void OnGUI()
        {
            if (!showTrainingControlsOnMenu)
                return;

            const float panelW = 360f;
            const float panelH = 110f;
            float x = (Screen.width - panelW) * 0.5f;
            float y = Screen.height - panelH - 24f;

            GUILayout.BeginArea(new Rect(x, y, panelW, panelH), GUI.skin.box);
            GUILayout.Label("<b>Hızlı Eğitim Ayarları</b>");

            // Training speed row
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Eğitim Hızı: {trainingTimeScale:F0}x", GUILayout.Width(130));
            if (GUILayout.Button("-", GUILayout.Width(28)))
                trainingTimeScale = Mathf.Clamp(trainingTimeScale - 2f, 1f, 50f);
            trainingTimeScale = Mathf.Round(GUILayout.HorizontalSlider(trainingTimeScale, 1f, 50f));
            if (GUILayout.Button("+", GUILayout.Width(28)))
                trainingTimeScale = Mathf.Clamp(trainingTimeScale + 2f, 1f, 50f);
            GUILayout.EndHorizontal();

            // Parallel arena count row
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Paralel Arena: {parallelArenaCount}", GUILayout.Width(130));
            if (GUILayout.Button("-", GUILayout.Width(28)))
                parallelArenaCount = Mathf.Clamp(parallelArenaCount - 2, 1, 64);
            parallelArenaCount = Mathf.RoundToInt(GUILayout.HorizontalSlider(parallelArenaCount, 1f, 64f));
            if (GUILayout.Button("+", GUILayout.Width(28)))
                parallelArenaCount = Mathf.Clamp(parallelArenaCount + 2, 1, 64);
            GUILayout.EndHorizontal();

            GUILayout.Label($"Efektif Hız: ~{parallelArenaCount * trainingTimeScale:F0}x");
            GUILayout.EndArea();
        }
    }
}
