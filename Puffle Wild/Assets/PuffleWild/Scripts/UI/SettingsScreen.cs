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
        [SerializeField] Sprite yellow;
        [SerializeField] Sprite yellowDown;
        [SerializeField] Sprite cream;
        [SerializeField] Sprite creamDown;
        [SerializeField] Button howToPlay;
        [SerializeField] Button powerUps;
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
            howToPlay.onClick.AddListener(() => flow.OpenHelp(false));
            powerUps.onClick.AddListener(() => flow.OpenHelp(true));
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
            Switch(musicOn, musicOff, SaveData.MusicOn);
            Switch(soundOn, soundOff, SaveData.SoundOn);
            languageText.text = texts.languages[texts.Current];
        }

        void Switch(Button left, Button right, bool on)
        {
            Paint(left, on, !on);
            Paint(right, !on, !on);
        }

        void Paint(Button b, bool chosen, bool mirrored)
        {
            b.image.sprite = chosen ? yellow : cream;
            SpriteState state = b.spriteState;
            state.pressedSprite = chosen ? yellowDown : creamDown;
            b.spriteState = state;
            b.GetComponent<MirrorImage>().Mirrored = mirrored;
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
