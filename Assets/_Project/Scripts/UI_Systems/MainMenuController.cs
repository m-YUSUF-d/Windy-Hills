using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WindyHills.Systems
{
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private string arenaSceneName = "Arena";

        [Header("Ses Ayarları")]
        [SerializeField] private AudioClip buttonClickSound;
        [SerializeField, Range(0f, 1f)] private float buttonClickVolume = 1f;

        [Header("Paralel Eğitim Ayarları")]
        [SerializeField, Range(1, 64)] private int parallelArenaCount = 16;
        [SerializeField, Range(1f, 50f)] private float trainingTimeScale = 15f;
        [SerializeField] private bool showTrainingControlsOnMenu = true;

        private const float QuitDelayMax = 0.4f;

        private void Awake()
        {
            if (GameSessionConfig.ParallelArenaCount > 0)
                parallelArenaCount = Mathf.Clamp(GameSessionConfig.ParallelArenaCount, 1, 64);

            if (GameSessionConfig.TrainingTimeScale > 0f)
                trainingTimeScale = Mathf.Clamp(GameSessionConfig.TrainingTimeScale, 1f, 50f);
        }

        public void StartUntrained()
        {
            PlayClickSound();
            GameSessionConfig.SelectedMode = AITrainingMode.Untrained;
            LoadArena();
        }

        public void StartPretrained()
        {
            PlayClickSound();
            GameSessionConfig.SelectedMode = AITrainingMode.Pretrained;
            LoadArena();
        }

        public void StartFastParallelTraining()
        {
            PlayClickSound();
            GameSessionConfig.SelectedMode = AITrainingMode.FastParallelTraining;
            GameSessionConfig.ParallelArenaCount = parallelArenaCount;
            GameSessionConfig.TrainingTimeScale = trainingTimeScale;
            LoadArena();
        }

        public void QuitGame()
        {
            PlayClickSound();
            StartCoroutine(QuitRoutine());
        }

        private IEnumerator QuitRoutine()
        {
            // Ses tamamen kesilmeden uygulama kapanmasın diye kısa bir bekleme
            float wait = buttonClickSound != null
                ? Mathf.Min(buttonClickSound.length, QuitDelayMax)
                : 0f;

            if (wait > 0f)
                yield return new WaitForSecondsRealtime(wait);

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

        /// <summary>
        /// Buton tıklama sesini çalar. Ses, sahne yüklenirken kesilmesin diye
        /// DontDestroyOnLoad olan geçici bir nesne üzerinden çalınır.
        /// </summary>
        private void PlayClickSound()
        {
            if (buttonClickSound == null)
                return;

            var go = new GameObject("ButtonClickSound");
            DontDestroyOnLoad(go);

            var source = go.AddComponent<AudioSource>();
            source.clip = buttonClickSound;
            source.volume = buttonClickVolume;
            source.spatialBlend = 0f; // 2D ses
            source.playOnAwake = false;
            source.Play();

            Destroy(go, buttonClickSound.length + 0.1f);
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
            {
                PlayClickSound();
                trainingTimeScale = Mathf.Clamp(trainingTimeScale - 2f, 1f, 50f);
            }
            trainingTimeScale = Mathf.Round(GUILayout.HorizontalSlider(trainingTimeScale, 1f, 50f));
            if (GUILayout.Button("+", GUILayout.Width(28)))
            {
                PlayClickSound();
                trainingTimeScale = Mathf.Clamp(trainingTimeScale + 2f, 1f, 50f);
            }
            GUILayout.EndHorizontal();

            // Parallel arena count row
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Paralel Arena: {parallelArenaCount}", GUILayout.Width(130));
            if (GUILayout.Button("-", GUILayout.Width(28)))
            {
                PlayClickSound();
                parallelArenaCount = Mathf.Clamp(parallelArenaCount - 2, 1, 64);
            }
            parallelArenaCount = Mathf.RoundToInt(GUILayout.HorizontalSlider(parallelArenaCount, 1f, 64f));
            if (GUILayout.Button("+", GUILayout.Width(28)))
            {
                PlayClickSound();
                parallelArenaCount = Mathf.Clamp(parallelArenaCount + 2, 1, 64);
            }
            GUILayout.EndHorizontal();

            GUILayout.Label($"Efektif Hız: ~{parallelArenaCount * trainingTimeScale:F0}x");
            GUILayout.EndArea();
        }
    }
}