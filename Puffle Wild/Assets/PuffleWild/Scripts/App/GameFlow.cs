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
        const string LastLesson = "1-5";
        const float AnnounceWait = 1f;
        const float CongratulateWait = 0.65f;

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
        [SerializeField] HelpMenuScreen helpMenu;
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
        InputAction pauseKey;
        Coroutine announcing;
        bool busy;
        bool meeting;
        bool helping;
        bool unlocked;
        bool lessonsDone;
        PuffleData foundPuffle;
        int newStars;

        public int[] ChosenPuffles => chosen;
        public int Zone => map.Zone;

        void Awake()
        {
            if (Application.platform != RuntimePlatform.WebGLPlayer) Application.targetFrameRate = 60;
            back = actions.FindAction("Menu/Back", true);
            pauseKey = actions.FindAction("Match/Pause", true);
            actions.FindActionMap("Menu").Enable();
            LoadChosen();
            map.LevelChosen += OpenLevelStart;
            map.ZoneChosen += OpenZone;
            map.GateClosed += ShowGateMessage;
            map.GateReady += ShowGatePrompt;
            match.Ended += ShowResult;
            match.PauseChanged += PauseChanged;
        }

        void LoadChosen()
        {
            for (int i = 0; i < chosen.Length; i++)
            {
                int saved = SaveData.Slot(i, -1);
                chosen[i] = database.Puffle(saved) != null && SaveData.HasPuffle(database, saved) ? saved : -1;
            }
        }

        void ClearChosen()
        {
            for (int i = 0; i < chosen.Length; i++) chosen[i] = -1;
        }

        void Start()
        {
            match.Leave();
            map.gameObject.SetActive(false);
            foreach (GameScreen s in new GameScreen[] { mapScreen, levelStart, puffleSelect, result, pause, helpMenu, collection, settings, help, reset }) s.gameObject.SetActive(false);
            fade.gameObject.SetActive(false);
            home.Show();
        }

        void Update()
        {
            if (busy || match.JustToggled || match.IsPlaying && !match.Paused) return;
            if (!back.WasPressedThisFrame() && !(match.Paused && pauseKey.WasPressedThisFrame())) return;
            GameScreen top = Top();
            if (top != null)
            {
                Sounds.Play(Sound.Back);
                top.Back();
            }
        }

        GameScreen Top()
        {
            foreach (GameScreen s in new GameScreen[] { reset, help, settings, collection, puffleSelect, result, pause, helpMenu, levelStart, mapScreen })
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
            if (announcing != null) StopCoroutine(announcing);
            announcing = null;
            if (SaveData.SeenWelcome)
            {
                if (!SaveData.SeenGateReady && map.HasGateToOpen) announcing = StartCoroutine(AnnounceGate(MapNodeView.StarsTime(newStars) + AnnounceWait));
                return;
            }
            SaveData.SeenWelcome = true;
            map.Interactive = false;
            mapScreen.ShowWelcome();
        }

        public void StartFirstLevel()
        {
            map.ChooseFirstLevel();
        }

        void ShowGateMessage()
        {
            map.Interactive = false;
            mapScreen.ShowGateMessage();
        }

        void ShowGatePrompt(int zone)
        {
            map.Interactive = false;
            mapScreen.ShowGatePrompt(zone);
        }

        IEnumerator AnnounceGate(float wait)
        {
            while (busy || meeting || mapScreen.Talking) yield return null;
            map.Interactive = false;
            yield return new WaitForSeconds(wait);
            if (busy || Top() != mapScreen) yield break;
            SaveData.SeenGateReady = true;
            mapScreen.ShowGateReady();
        }

        public IEnumerator LookAtGate()
        {
            return map.LookAtGate();
        }

        public void OpenGate(int zone)
        {
            SaveData.OpenZone(zone);
            map.OpenGate(zone);
        }

        public void OpenPreviousZone()
        {
            OpenZone(map.Zone - 1);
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
            PuffleData found = null;
            if (r.won)
            {
                int before = SaveData.Stars(r.level);
                bool first = before == 0;
                newStars = Mathf.Max(newStars, r.stars - before);
                unlocked |= first;
                SaveData.Record(r.level, r.stars, r.score);
                if (first && r.level.bonus) found = database.Puffle(r.level.givesPuffle);
                if (found != null)
                {
                    foundPuffle = found;
                    SaveData.NewPuffle = true;
                }
                else if (r.level.celebrateEveryWin) foundPuffle = database.Puffle(r.level.givesPuffle);
                if (r.level.Key == LastLesson && !SaveData.SeenLessonsDone) lessonsDone = true;
            }
            result.Show();
            result.Open(r, found);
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
                bool bonusOpened = unlocked && map.OpensBonus(chosenLevel);
                if (foundPuffle || bonusOpened || lessonsDone) map.Interactive = false;
                if (foundPuffle) StartCoroutine(ShowFound(foundPuffle, newStars));
                else if (bonusOpened) mapScreen.ShowBonusHint();
                else if (lessonsDone)
                {
                    SaveData.SeenLessonsDone = true;
                    mapScreen.ShowLessonsDone();
                }
                bool talkFirst = lessonsDone;
                map.Celebrate(chosenLevel, newStars, unlocked, () => !talkFirst || !mapScreen.Talking);
                newStars = 0;
                unlocked = false;
                foundPuffle = null;
                lessonsDone = false;
            });
        }

        IEnumerator ShowFound(PuffleData puffle, int stars)
        {
            meeting = true;
            while (busy) yield return null;
            busy = true;
            fade.color = Color.clear;
            fade.gameObject.SetActive(true);
            yield return new WaitForSeconds(MapNodeView.StarsTime(stars) + CongratulateWait);
            yield return map.Congratulate();
            if (puffle.penguinSnuggle != null) yield return map.Snuggle(chosenLevel);
            fade.gameObject.SetActive(false);
            busy = false;
            meeting = false;
            mapScreen.ShowPuffleFound(chosenLevel.lastChallenge);
        }

        void PauseChanged(bool paused)
        {
            if (paused)
            {
                if (helping) helpMenu.Show();
                else pause.Show();
                return;
            }
            helping = false;
            pause.Hide();
            helpMenu.Hide();
        }

        public void ResumeLevel()
        {
            match.SetPaused(false);
        }

        public void PauseLevel()
        {
            match.TogglePause();
        }

        public void OpenHelpMenu()
        {
            if (match.Paused || !match.IsPlaying) return;
            helping = true;
            match.SetPaused(true);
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

        public void OpenHelp(bool powers)
        {
            help.Open(powers);
        }

        public void AskReset()
        {
            reset.Show();
        }

        public void ResetProgress()
        {
            Go(() =>
            {
                match.Leave();
                SaveData.ResetProgress(database);
                ClearChosen();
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
                else if (helpMenu.isActiveAndEnabled) helpMenu.Focus();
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
