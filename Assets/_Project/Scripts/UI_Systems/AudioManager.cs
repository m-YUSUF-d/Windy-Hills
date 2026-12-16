using UnityEngine;
using UnityEngine.SceneManagement;

namespace WindyHills.Systems
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Ses Kaynakları")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource musicLoopSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Müzik Klipleri")]
        [SerializeField] private AudioClip arenaMusic;
        [SerializeField] private AudioClip arenaMusicLoop;
        [SerializeField] private string arenaSceneName = "Arena";
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.65f;

        [Header("Efekt Klipleri")]
        [SerializeField] private AudioClip shadowBoltSfx;
        [SerializeField] private AudioClip sealTrapSfx;
        [SerializeField] private AudioClip shockwaveSfx;
        [SerializeField] private AudioClip hitSfx;

        private bool _isPlayingArenaTrack;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            EnsureLoopSource();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void Start()
        {
            HandleSceneMusic(SceneManager.GetActiveScene().name);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            HandleSceneMusic(scene.name);
        }

        private void EnsureLoopSource()
        {
            if (musicLoopSource == null)
            {
                musicLoopSource = gameObject.AddComponent<AudioSource>();
                musicLoopSource.playOnAwake = false;
                musicLoopSource.spatialBlend = 0f;
            }

            if (musicSource != null)
                musicSource.volume = musicVolume;

            musicLoopSource.volume = musicVolume;
        }

        private void HandleSceneMusic(string sceneName)
        {
            if (sceneName == arenaSceneName)
            {
                PlayArenaMusic();
            }
            else
            {
                StopMusic();
            }
        }

        public void PlayArenaMusic()
        {
            if (_isPlayingArenaTrack)
                return;

            if (arenaMusic != null && arenaMusicLoop != null)
            {
                PlayIntroThenLoop(arenaMusic, arenaMusicLoop);
                _isPlayingArenaTrack = true;
            }
            else if (arenaMusic != null)
            {
                PlayMusic(arenaMusic, true);
                _isPlayingArenaTrack = true;
            }
        }

        public void PlayIntroThenLoop(AudioClip introClip, AudioClip loopClip)
        {
            if (musicSource == null || introClip == null || loopClip == null)
                return;

            EnsureLoopSource();

            musicSource.Stop();
            musicLoopSource.Stop();

            musicSource.clip = introClip;
            musicSource.loop = false;
            musicSource.volume = musicVolume;

            musicLoopSource.clip = loopClip;
            musicLoopSource.loop = true;
            musicLoopSource.volume = musicVolume;

            double startTime = AudioSettings.dspTime + 0.05;
            double introDuration = (double)introClip.samples / introClip.frequency;

            musicSource.PlayScheduled(startTime);
            musicLoopSource.PlayScheduled(startTime + introDuration);
        }

        public void PlayMusic(AudioClip clip, bool loop = true)
        {
            if (musicSource == null || clip == null) return;
            if (musicSource.clip == clip && musicSource.isPlaying) return;

            if (musicLoopSource != null)
                musicLoopSource.Stop();

            musicSource.clip = clip;
            musicSource.loop = loop;
            musicSource.volume = musicVolume;
            musicSource.Play();
        }

        public void StopMusic()
        {
            _isPlayingArenaTrack = false;

            if (musicSource != null)
                musicSource.Stop();

            if (musicLoopSource != null)
                musicLoopSource.Stop();
        }

        public void PlaySFX(AudioClip clip, float volumeScale = 1f)
        {
            if (sfxSource == null || clip == null) return;
            sfxSource.PlayOneShot(clip, volumeScale);
        }

        public void PlayShadowBolt() => PlaySFX(shadowBoltSfx);
        public void PlaySealTrap() => PlaySFX(sealTrapSfx);
        public void PlayShockwave() => PlaySFX(shockwaveSfx);
        public void PlayHit() => PlaySFX(hitSfx);
    }
}
