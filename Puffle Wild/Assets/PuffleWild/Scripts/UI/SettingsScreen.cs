using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PuffleWild
{
    public class SettingsScreen : GameScreen
    {
        [SerializeField] Sounds sounds;
        [SerializeField] Button musicOn;
        [SerializeField] Button musicOff;
        [SerializeField] Button soundOn;
        [SerializeField] Button soundOff;
        [SerializeField] Button howToPlay;
        [SerializeField] Button language;
        [SerializeField] Button resetProgress;
        [SerializeField] TMP_Text languageText;
        [SerializeField] TMP_Text versionText;

        protected override void Awake()
        {
            base.Awake();
            musicOn.onClick.AddListener(() => Set(true, SaveData.SoundOn));
            musicOff.onClick.AddListener(() => Set(false, SaveData.SoundOn));
            soundOn.onClick.AddListener(() => Set(SaveData.MusicOn, true));
            soundOff.onClick.AddListener(() => Set(SaveData.MusicOn, false));
            howToPlay.onClick.AddListener(() => flow.OpenHelp(this));
            language.onClick.AddListener(NextLanguage);
            resetProgress.onClick.AddListener(flow.AskReset);
        }

        public override void Show()
        {
            base.Show();
            ShowVersion();
            Refresh();
        }

        void ShowVersion()
        {
            versionText.text = texts.Get("pw_settings.stage.version_text").Replace("#version#", Application.version) + "\nUnity " + Application.unityVersion;
        }

        void Set(bool music, bool sound)
        {
            SaveData.MusicOn = music;
            SaveData.SoundOn = sound;
            sounds.ApplySettings();
            Refresh();
        }

        void Refresh()
        {
            Shade(musicOn, SaveData.MusicOn);
            Shade(musicOff, !SaveData.MusicOn);
            Shade(soundOn, SaveData.SoundOn);
            Shade(soundOff, !SaveData.SoundOn);
            languageText.text = texts.languages[texts.Current];
        }

        static void Shade(Button b, bool active)
        {
            b.image.color = active ? Color.white : new Color(0.55f, 0.55f, 0.6f, 1f);
        }

        void NextLanguage()
        {
            SaveData.Language = (texts.Current + 1) % texts.languages.Length;
            foreach (LocalizedText t in FindObjectsByType<LocalizedText>(FindObjectsInactive.Include)) t.Refresh();
            ShowVersion();
            Refresh();
        }

        public override void Back()
        {
            flow.CloseOverlay(this);
        }
    }
}
