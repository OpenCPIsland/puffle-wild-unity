using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PuffleWild
{
    public class GameFlow : MonoBehaviour
    {
        const float MatchView = 5.4375f;
        const string FirstBonusOpener = "1-9";

        [SerializeField] GameDatabase database;
        [SerializeField] Camera view;
        [SerializeField] MatchGame match;
        [SerializeField] MapView map;
        [SerializeField] HomeScreen home;
        [SerializeField] MapScreen mapScreen;
        [SerializeField] LevelStartScreen levelStart;
        [SerializeField] PuffleSelectScreen puffleSelect;
        [SerializeField] ResultScreen result;
        [SerializeField] PauseScreen pause;
        [SerializeField] CollectionScreen collection;
        [SerializeField] SettingsScreen settings;
        [SerializeField] HelpScreen help;
        [SerializeField] ResetScreen reset;
        [SerializeField] Image fade;
        [SerializeField] InputActionAsset actions;

        GameScreen returnTo;
        LevelData chosenLevel;
        readonly int[] chosen = new int[3];
        InputAction back;
        bool busy;
        bool unlocked;
        bool bonusOpened;
        PuffleData wonPuffle;
        int newStars;

        public int[] ChosenPuffles => chosen;

        void Awake()
        {
            if (Application.platform != RuntimePlatform.WebGLPlayer) Application.targetFrameRate = 60;
            back = actions.FindAction("Menu/Back", true);
            actions.FindActionMap("Menu").Enable();
            LoadChosen();
            map.LevelChosen += OpenLevelStart;
            map.ZoneChosen += OpenZone;
            map.GateClosed += ShowGateMessage;
            match.Ended += ShowResult;
            match.PauseChanged += PauseChanged;
        }

        void LoadChosen()
        {
            chosen[0] = SaveData.Slot(0, 0);
            chosen[1] = SaveData.Slot(1, 5);
            chosen[2] = SaveData.Slot(2, 2);
            for (int i = 0; i < chosen.Length; i++) if (!SaveData.HasPuffle(database, chosen[i])) chosen[i] = -1;
        }

        void Start()
        {
            match.Leave();
            map.gameObject.SetActive(false);
            foreach (GameScreen s in new GameScreen[] { mapScreen, levelStart, puffleSelect, result, pause, collection, settings, help, reset }) s.gameObject.SetActive(false);
            fade.gameObject.SetActive(false);
            home.Show();
        }

        void Update()
        {
            if (busy || match.IsPlaying && !match.Paused || !back.WasPressedThisFrame()) return;
            GameScreen top = Top();
            if (top != null)
            {
                Sounds.Play(Sound.Back);
                top.Back();
            }
        }

        GameScreen Top()
        {
            foreach (GameScreen s in new GameScreen[] { reset, help, settings, collection, puffleSelect, result, pause, levelStart, mapScreen })
                if (s.isActiveAndEnabled) return s;
            return null;
        }

        void Go(Action change)
        {
            if (!busy) StartCoroutine(Fade(change));
        }

        IEnumerator Fade(Action change)
        {
            busy = true;
            fade.gameObject.SetActive(true);
            yield return FadeTo(0f, 1f);
            change();
            yield return null;
            yield return FadeTo(1f, 0f);
            fade.gameObject.SetActive(false);
            busy = false;
        }

        IEnumerator FadeTo(float from, float to)
        {
            float time = 0f;
            while (time < 0.22f)
            {
                fade.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, time / 0.22f));
                yield return null;
                time += Time.unscaledDeltaTime;
            }
            fade.color = new Color(0f, 0f, 0f, to);
        }

        public void OpenHome()
        {
            Go(() =>
            {
                map.gameObject.SetActive(false);
                mapScreen.Hide();
                home.Show();
            });
        }

        public void OpenMap()
        {
            Go(() =>
            {
                home.Hide();
                ShowMap(SaveData.LastZone, null);
            });
        }

        void ShowMap(int zone, LevelData at)
        {
            MapData data = Array.Find(database.maps, m => m.zone == zone) ?? database.maps[0];
            SaveData.LastZone = data.zone;
            match.Leave();
            map.gameObject.SetActive(true);
            map.Interactive = true;
            map.Show(data);
            if (at != null) map.GoToLevel(at);
            mapScreen.Show();
            Sounds.Music(data.mapMusic);
        }

        void ShowGateMessage()
        {
            map.Interactive = false;
            mapScreen.ShowGateMessage();
        }

        public void FreeMap()
        {
            map.Interactive = true;
        }

        void OpenZone(int zone)
        {
            Go(() => ShowMap(zone, null));
        }

        void OpenLevelStart(LevelData level)
        {
            if (busy) return;
            chosenLevel = level;
            SaveData.SetLastLevel(level);
            map.Interactive = false;
            if (!level.PicksPuffles)
            {
                StartLevel(level);
                return;
            }
            levelStart.Open(level);
            levelStart.Show();
        }

        public void CloseLevelStart()
        {
            Sounds.Play(Sound.WindowClose);
            levelStart.Hide();
            map.Interactive = true;
        }

        public void OpenPuffleSelect(int slot)
        {
            levelStart.Hide();
            puffleSelect.Show();
            puffleSelect.Open(slot);
        }

        public void ClosePuffleSelect()
        {
            puffleSelect.Hide();
            levelStart.Show();
        }

        public void Choose(int slot, int puffle)
        {
            chosen[slot] = puffle;
            SaveData.SetSlot(slot, puffle);
        }

        public void StartChosenLevel()
        {
            StartLevel(chosenLevel);
        }

        public void StartLevel(LevelData level)
        {
            Go(() => PlayNow(level));
        }

        void PlayNow(LevelData level)
        {
            chosenLevel = level;
            home.Hide();
            levelStart.Hide();
            puffleSelect.Hide();
            result.Hide();
            mapScreen.Hide();
            map.gameObject.SetActive(false);
            view.orthographicSize = MatchView;
            view.transform.position = new Vector3(0f, 0f, -30f);
            MapData data = Array.Find(database.maps, m => m.zone == level.zone);
            Sounds.Music(data.levelMusic);
            match.Begin(level, level.PicksPuffles ? (int[])chosen.Clone() : new[] { -1, -1, -1 });
        }

        void ShowResult(MatchResult r)
        {
            if (r.won)
            {
                int before = SaveData.Stars(r.level);
                bool first = before == 0;
                newStars = Mathf.Max(newStars, r.stars - before);
                unlocked |= first;
                SaveData.Record(r.level, r.stars, r.score);
                if (first && r.level.givesPuffle >= 0) LoadChosen();
                if (first && r.level.bonus) wonPuffle = database.Puffle(r.level.givesPuffle);
                if (first && r.level.Key == FirstBonusOpener) bonusOpened = true;
            }
            result.Show();
            result.Open(r);
        }

        public void ReplayLevel()
        {
            StartLevel(chosenLevel);
        }

        public void LeaveResult()
        {
            Go(() =>
            {
                result.Hide();
                ShowMap(chosenLevel.zone, chosenLevel);
                map.Celebrate(chosenLevel, newStars, unlocked);
                newStars = 0;
                unlocked = false;
                if (wonPuffle != null || bonusOpened) map.Interactive = false;
                if (wonPuffle != null) mapScreen.ShowReward(wonPuffle);
                else if (bonusOpened) mapScreen.ShowBonusHint();
                wonPuffle = null;
                bonusOpened = false;
            });
        }

        void PauseChanged(bool paused)
        {
            if (paused) pause.Show();
            else pause.Hide();
        }

        public void ResumeLevel()
        {
            match.SetPaused(false);
        }

        public void PauseLevel()
        {
            match.TogglePause();
        }

        public void QuitLevel()
        {
            match.SetPaused(false);
            Go(() => ShowMap(chosenLevel.zone, chosenLevel));
        }

        public void OpenCollection(GameScreen from)
        {
            Overlay(collection, from);
        }

        public void OpenSettings(GameScreen from)
        {
            Overlay(settings, from);
        }

        public void OpenHelp(GameScreen from)
        {
            help.Show();
        }

        public void AskReset()
        {
            reset.Show();
        }

        public void ResetProgress()
        {
            Go(() =>
            {
                SaveData.ResetProgress(database);
                LoadChosen();
                chosenLevel = null;
                reset.Hide();
                settings.Hide();
                mapScreen.Hide();
                map.gameObject.SetActive(false);
                home.Hide();
                home.Show();
            });
        }

        void Overlay(GameScreen screen, GameScreen from)
        {
            returnTo = from;
            map.Interactive = false;
            screen.Show();
        }

        public void CloseOverlay(GameScreen screen)
        {
            screen.Hide();
            if (screen == help || screen == reset)
            {
                if (settings.isActiveAndEnabled) settings.Focus();
                return;
            }
            map.Interactive = true;
            if (returnTo != null) returnTo.Focus();
        }

        void OnApplicationPause(bool away)
        {
            if (away && match.IsPlaying) match.SetPaused(true);
        }
    }
}
