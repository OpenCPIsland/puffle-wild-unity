using System.Collections;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace PuffleWild
{
    [NoAutoStaticsCleanup]
    public class Sounds : MonoBehaviour
    {
        [SerializeField] SoundBank bank;
        [SerializeField] AudioSource effects;
        [SerializeField] AudioSource loops;
        [SerializeField] AudioSource music;

        static Sounds current;
        AudioSource quiet;
        Coroutine fade;

        void Awake()
        {
            current = this;
#if UNITY_WEBGL
            quiet = gameObject.AddComponent<AudioSource>();
            quiet.playOnAwake = false;
            Boost(quiet);
            Boost(loops);
            Boost(music);
#else
            quiet = effects;
            AudioListener ear = FindAnyObjectByType<AudioListener>(FindObjectsInactive.Include);
            if (ear != null) ear.gameObject.AddComponent<Loudness>().Gain = bank.loudness;
#endif
            ApplySettings();
        }

#if UNITY_WEBGL
        void Start()
        {
            if (bank.webBoost != null) bank.webBoost.audioMixer.SetFloat("Boost", 20f * Mathf.Log10(bank.loudness));
        }
#endif

        public static void Boost(AudioSource source)
        {
#if UNITY_WEBGL
            if (current != null) source.outputAudioMixerGroup = current.bank.webBoost;
#endif
        }

        void PlayClip(AudioClip clip, float volume)
        {
            bool loud = quiet != effects && System.Array.IndexOf(bank.loudClips, clip) >= 0;
            (loud ? effects : quiet).PlayOneShot(clip, volume);
        }

        void OnDestroy()
        {
            if (current == this) current = null;
        }

        public void ApplySettings()
        {
            effects.mute = quiet.mute = loops.mute = !SaveData.SoundOn;
            music.mute = !SaveData.MusicOn;
        }

        SoundEntry Find(Sound sound)
        {
            foreach (SoundEntry e in bank.sounds) if (e.sound == sound) return e;
            return null;
        }

        public static void Play(Sound sound)
        {
            if (current == null) return;
            SoundEntry e = current.Find(sound);
            if (e == null || e.clips.Length == 0) return;
            current.PlayClip(e.clips[Random.Range(0, e.clips.Length)], e.volume);
        }

        public static void PlayMatch(int step)
        {
            if (current == null) return;
            SoundEntry e = current.Find(Sound.Match);
            if (e == null || e.clips.Length == 0) return;
            current.PlayClip(e.clips[Mathf.Min(step, e.clips.Length - 1)], e.volume);
        }

        public static void Play(AudioClip clip)
        {
            if (current != null && clip != null) current.PlayClip(clip, 1f);
        }

        public static void Loop(AudioClip clip)
        {
            if (current == null) return;
            current.loops.Stop();
            current.loops.clip = clip;
            current.loops.loop = true;
            if (clip != null) current.loops.Play();
        }

        public static AudioClip TitleMusic => current == null ? null : current.bank.titleMusic;

        public static void Music(AudioClip clip)
        {
            if (current == null || current.music.clip == clip && current.music.isPlaying) return;
            if (current.fade != null) current.StopCoroutine(current.fade);
            current.fade = current.StartCoroutine(current.ChangeMusic(clip));
        }

        IEnumerator ChangeMusic(AudioClip clip)
        {
            float top = bank.musicVolume;
            while (music.isPlaying && music.volume > 0.01f)
            {
                music.volume -= top * Time.unscaledDeltaTime * 3f;
                yield return null;
            }
            music.Stop();
            music.clip = clip;
            music.loop = true;
            music.volume = top;
            if (clip != null) music.Play();
        }
    }
}
