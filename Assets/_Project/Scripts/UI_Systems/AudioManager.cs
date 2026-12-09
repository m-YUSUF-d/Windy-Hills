using UnityEngine;

namespace WindyHills.Systems
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Ses Kaynakları")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Varsayılan Klipler (Üye 1'den gelince bağlanacak)")]
        [SerializeField] private AudioClip arenaMusic;
        [SerializeField] private AudioClip shadowBoltSfx;
        [SerializeField] private AudioClip sealTrapSfx;
        [SerializeField] private AudioClip shockwaveSfx;
        [SerializeField] private AudioClip hitSfx;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            if (arenaMusic != null)
            {
                PlayMusic(arenaMusic);
            }
        }

        public void PlayMusic(AudioClip clip, bool loop = true)
        {
            if (musicSource == null || clip == null) return;
            if (musicSource.clip == clip && musicSource.isPlaying) return;

            musicSource.clip = clip;
            musicSource.loop = loop;
            musicSource.Play();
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