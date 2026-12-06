using UnityEngine;

namespace AyazAta
{
    public class AyazAudio : MonoBehaviour
    {
        public static AyazAudio Instance { get; private set; }

        [Header("Фон")]
        public AudioClip[] music;
        public AudioClip wind;
        [Range(0f, 1f)] public float musicVolume = 0.35f;
        [Range(0f, 1f)] public float windVolume = 0.25f;

        [Header("Эффекты")]
        public AudioClip jump;
        public AudioClip build;
        public AudioClip snowball;
        public AudioClip gift;
        public AudioClip giftDrop;
        public AudioClip hit;
        public AudioClip stomp;
        public AudioClip checkpoint;
        public AudioClip noSnow;
        public AudioClip tick;
        public AudioClip windUp;
        public AudioClip win;
        public AudioClip lose;
        [Range(0f, 1f)] public float sfxVolume = 0.8f;

        AudioSource musicSource, windSource, sfxSource;

        void Awake()
        {
            Instance = this;
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.volume = musicVolume;
            musicSource.playOnAwake = false;
            windSource = Loop(wind, windVolume);
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            NextTrack();
        }

        int track = -1;

        void Update()
        {
            if (!musicSource.isPlaying)
                NextTrack();
        }

        void NextTrack()
        {
            if (music == null || music.Length == 0)
                return;
            track = (track + 1) % music.Length;
            musicSource.clip = music[track];
            if (musicSource.clip != null)
                musicSource.Play();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        AudioSource Loop(AudioClip clip, float volume)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = true;
            s.volume = volume;
            s.playOnAwake = false;
            if (clip != null) s.Play();
            return s;
        }

        public static void Play(AudioClip clip, float volume = 1f)
        {
            if (Instance == null || clip == null)
                return;
            Instance.sfxSource.PlayOneShot(clip, Instance.sfxVolume * volume);
        }

        public static void PlayFinal(bool won)
        {
            if (Instance == null)
                return;
            Instance.musicSource.volume = Instance.musicVolume * 0.3f;
            Play(won ? Instance.win : Instance.lose);
        }

        public static void SetWind(float multiplier)
        {
            if (Instance == null || Instance.windSource == null)
                return;
            Instance.windSource.volume = Mathf.Clamp01(Instance.windVolume * multiplier);
        }

        public static void ResetMusic()
        {
            if (Instance == null)
                return;
            Instance.sfxSource.Stop();
            Instance.musicSource.volume = Instance.musicVolume;
        }
    }
}
