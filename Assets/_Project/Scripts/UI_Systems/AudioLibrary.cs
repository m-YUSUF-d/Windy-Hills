using UnityEngine;

namespace WindyHills.Systems
{
    [CreateAssetMenu(fileName = "AudioLibrary", menuName = "Windy Hills/Audio Library")]
    public class AudioLibrary : ScriptableObject
    {
        [Header("Arka Plan Müzikleri (BGM)")]
        public AudioClip menuBGM;
        public AudioClip arenaBGM;
        public AudioClip finalPeaceBGM;

        [Header("Aksiyon Sesleri (SFX)")]
        public AudioClip jumpSFX;
        public AudioClip shadowBoltSFX;
        public AudioClip trapPlaceSFX;
        public AudioClip trapExplodeSFX;
        public AudioClip shockwaveSFX;
        public AudioClip hurtSFX;
        public AudioClip soulAbsorbSFX;
        public AudioClip buttonClickSFX;
    }
}