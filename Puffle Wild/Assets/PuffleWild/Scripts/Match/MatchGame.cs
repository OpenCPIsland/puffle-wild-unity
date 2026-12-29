using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PuffleWild
{
    public class MatchResult
    {
        public LevelData level;
        public bool won;
        public int score;
        public int stars;
        public LoseReason reason;
        public BerryColor missingColor;
        public int missing;
    }

    public class MatchGame : MonoBehaviour
    {
        const float LeftoverWait = 2f;
        const float ResultWait = 0.35f;
        const int WarningMoves = 6;

        [SerializeField] Board board;
        [SerializeField] PuffleStand stand;
        [SerializeField] PufflePowers powers;
        [SerializeField] MatchHud hud;
        [SerializeField] TutorialPlayer tutorial;
        [SerializeField] GameObject world;

        readonly Dictionary<BerryColor, int> collected = new Dictionary<BerryColor, int>();
        LevelData level;
        int[] chosen;
        int score;
        int stars;
        int moves;
        float seconds;
        int berriesThisMove;
        int movesWithChargedPuffle;
        bool powerReminded;
        bool goalsShown;
        bool goalReached;
        bool over;
        bool paused;
        bool usingPower;
        int toggledFrame;
        int warnedSecond;

        public LevelData Level => level;
        public bool AcceptsInput => level != null && goalsShown && !over && !paused && !usingPower && !hud.MessageBlocks;
        public bool GoalsShown => goalsShown;
        public bool IsPlaying => level != null && !over;
        public bool Paused => paused;
        public bool JustToggled => toggledFrame == Time.frameCount;
        public int Score => score;
        public int Moves => moves;
        public int PowersUsed { get; private set; }
        public Board Board => board;
        public PuffleStand Stand => stand;

        public event Action<MatchResult> Ended;
        public event Action<bool> PauseChanged;

        void Awake()
        {
            board.Scored += AddScore;
            board.BerryEaten += BerryGone;
            board.MoveUsed += UseMove;
            board.Settled += BoardSettled;
            board.Shuffling += () => hud.Praise(-1);
            powers.Bonus += GiveBonus;
            powers.BonusPoints += AddScore;
        }

        public void Begin(LevelData data, int[] puffles)
        {
            StopAllCoroutines();
            level = data;
            chosen = puffles;
            score = stars = berriesThisMove = movesWithChargedPuffle = PowersUsed = 0;
            powerReminded = false;
            collected.Clear();
            moves = data.moves;
            seconds = data.seconds;
            warnedSecond = 0;
            goalsShown = goalReached = over = usingPower = false;
            SetPaused(false);
            world.SetActive(true);
            hud.gameObject.SetActive(true);
            stand.Clear();
            for (int i = 0; i < stand.Count; i++) stand.SetPuffle(i, i < puffles.Length ? puffles[i] : -1);
            board.Build(data);
            hud.Setup(data);
            hud.ShowLimit(moves, seconds, data.HasTimer);
            Sounds.Play(Sound.LevelStart);
            StartCoroutine(Intro());
        }

        IEnumerator Intro()
        {
            if (level.script != null) tutorial.Begin(level.script);
            else tutorial.Stop();
            yield return null;
            while (!board.IsIdle) yield return null;
            yield return hud.ShowBrief();
            goalsShown = true;
        }

        public void Restart()
        {
            Begin(level, chosen);
        }

        public void Leave()
        {
            StopAllCoroutines();
            tutorial.Stop();
            SetPaused(false);
            board.Clear();
            stand.Clear();
            level = null;
            world.SetActive(false);
            hud.gameObject.SetActive(false);
            Sounds.Loop(null);
        }

        public void TogglePause()
        {
            if (level == null || over) return;
            SetPaused(!paused);
        }

        public void SetPaused(bool value)
        {
            if (paused == value) return;
            paused = value;
            toggledFrame = Time.frameCount;
            Time.timeScale = value ? 0f : 1f;
            PauseChanged?.Invoke(value);
        }

        void Update()
        {
            if (level == null || !level.HasTimer || over || paused || usingPower || !goalsShown || tutorial.HoldsClock) return;
            if (seconds <= 0f) return;
            seconds = Mathf.Max(0f, seconds - Time.deltaTime);
            int whole = Mathf.CeilToInt(seconds);
            if (whole <= 10 && whole != warnedSecond && whole > 0)
            {
                warnedSecond = whole;
                Sounds.Play(Sound.TimeWarning);
            }
            hud.ShowLimit(moves, seconds, true);
            if (seconds <= 0f) StartCoroutine(Finish());
        }

        void AddScore(int points, Vector3 where)
        {
            score += points;
            hud.ShowScore(score);
            hud.FloatPoints(points, where);
            int now = score >= level.star3 ? 3 : score >= level.star2 ? 2 : score >= level.star1 ? 1 : 0;
            if (now > stars)
            {
                stars = now;
                Sounds.Play(Sound.StarEarned);
                hud.ShowStars(stars);
            }
        }

        void BerryGone(BerryColor color, Vector3 where)
        {
            berriesThisMove++;
            collected.TryGetValue(color, out int n);
            collected[color] = n + 1;
            foreach (BerryGoal g in level.berryGoals)
                if (g.color == color) hud.ShowBerryGoal(color, Mathf.Max(0, g.amount - n - 1));
            stand.Feed(color, where);
        }

        void UseMove()
        {
            berriesThisMove = 0;
            if (level.moves > 0)
            {
                moves = Mathf.Max(0, moves - 1);
                if (moves < WarningMoves && !level.HasTimer) Sounds.Play(Sound.MovesWarning);
                hud.ShowLimit(moves, seconds, level.HasTimer);
                if (OutOfMoves) StartCoroutine(Finish());
            }
            bool charged = false;
            for (int i = 0; i < stand.Count; i++) charged |= !stand.IsHidden(i) && stand.PuffleAt(i).IsCharged;
            movesWithChargedPuffle = charged ? movesWithChargedPuffle + 1 : 0;
        }

        void BoardSettled()
        {
            if (level == null) return;
            hud.ShowSnow(board.SnowLeft());
            if (berriesThisMove >= 12) hud.Praise(berriesThisMove);
            berriesThisMove = 0;
            if (over) return;
            if (!goalReached && GoalsMet(out _, out _, out _) && level.script == null)
            {
                goalReached = true;
                if (!SaveData.GoalMessageOff) hud.ShowMessage("goal", true);
            }
            else if (!powerReminded && movesWithChargedPuffle >= 3 && level.script == null)
            {
                powerReminded = true;
                hud.ShowMessage("charged", true);
            }
        }

        bool OutOfMoves => level.moves > 0 && moves <= 0;

        bool GoalsMet(out LoseReason reason, out BerryColor color, out int missing)
        {
            reason = LoseReason.Score;
            color = BerryColor.None;
            missing = 0;
            foreach (BerryGoal g in level.berryGoals)
            {
                collected.TryGetValue(g.color, out int n);
                if (n >= g.amount) continue;
                reason = LoseReason.Berries;
                color = g.color;
                missing = g.amount - n;
                return false;
            }
            if (level.clearSnow && board.SnowLeft() > 0)
            {
                reason = LoseReason.Snow;
                missing = board.SnowLeft();
                return false;
            }
            return score >= level.scoreGoal;
        }

        public void TapPuffle(int slot)
        {
            if (!AcceptsInput || stand.IsHidden(slot)) return;
            Puffle p = stand.PuffleAt(slot);
            if (!p.Ready || !board.IsIdle || !tutorial.AllowsPower)
            {
                Sounds.Play(Sound.PuffleNotReady);
                return;
            }
            stand.ShowPowerText(slot);
            StartCoroutine(UsePower(p));
        }

        IEnumerator UsePower(Puffle p)
        {
            usingPower = true;
            movesWithChargedPuffle = 0;
            berriesThisMove = 0;
            yield return powers.Use(p, level.HasTimer);
            PowersUsed++;
            usingPower = false;
        }

        void GiveBonus(int extraMoves, int extraSeconds)
        {
            moves += extraMoves;
            seconds += extraSeconds;
            hud.ShowLimit(moves, seconds, level.HasTimer);
            hud.FloatBonus(extraMoves > 0 ? "+" + extraMoves : "+" + extraSeconds);
        }

        IEnumerator Finish()
        {
            if (over) yield break;
            over = true;
            tutorial.Stop();
            board.Locked = true;
            hud.ShowLogo();
            float shown = Time.time;
            while (!board.IsIdle) yield return null;
            if (board.HasLeftovers) yield return new WaitForSeconds(Mathf.Max(0f, shown + LeftoverWait - Time.time));
            yield return board.FireLeftovers();
            MatchResult r = new MatchResult { level = level };
            r.won = GoalsMet(out r.reason, out r.missingColor, out r.missing);
            r.score = score;
            r.stars = r.won ? Mathf.Max(1, stars) : 0;
            stand.Celebrate(r.won);
            Sounds.Loop(null);
            Sounds.Play(r.won ? Sound.LevelWin : Sound.LevelFail);
            yield return new WaitForSeconds(ResultWait);
            Ended?.Invoke(r);
        }
    }
}
