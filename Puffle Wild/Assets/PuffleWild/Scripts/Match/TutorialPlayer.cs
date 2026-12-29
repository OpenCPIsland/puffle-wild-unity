using System.Collections;
using UnityEngine;

namespace PuffleWild
{
    public class TutorialPlayer : MonoBehaviour
    {
        [SerializeField] MatchGame game;
        [SerializeField] MatchHud hud;
        [SerializeField] TextTable texts;

        bool running;
        bool talking;
        bool locked;

        public bool HoldsClock => talking && hud.MessageShown;
        public bool AllowsPower => !running || !game.Board.HasForcedMove;

        public void Begin(LevelScript script)
        {
            Stop();
            running = talking = true;
            StartCoroutine(Play(script));
        }

        public void Stop()
        {
            StopAllCoroutines();
            running = talking = false;
            locked = false;
            game.Board.Locked = false;
            game.Board.ClearForcedMove();
            hud.CloseMessage();
        }

        IEnumerator Play(LevelScript script)
        {
            Board board = game.Board;
            PuffleStand stand = game.Stand;
            board.Locked = true;
            foreach (TutorialStep s in script.steps)
            {
                switch (s.action)
                {
                    case TutorialAction.WaitForGoals:
                        while (!game.GoalsShown) yield return null;
                        break;
                    case TutorialAction.WaitSeconds:
                        yield return new WaitForSeconds(s.amount);
                        break;
                    case TutorialAction.WaitForBoard:
                        yield return null;
                        while (!board.IsIdle) yield return null;
                        break;
                    case TutorialAction.WaitForPuffleToEat:
                        while (stand.PuffleAt(0) != null && stand.PuffleAt(0).OnTheWay > 0) yield return null;
                        break;
                    case TutorialAction.WaitForPower:
                        int before = game.PowersUsed;
                        while (game.PowersUsed == before) yield return null;
                        break;
                    case TutorialAction.ShowMessage:
                        hud.ShowText(texts.Get(s.textKey), s.pose, false);
                        break;
                    case TutorialAction.ShowMessageAndWait:
                        hud.ShowText(texts.Get(s.textKey), s.pose, true);
                        while (hud.MessageShown) yield return null;
                        break;
                    case TutorialAction.CloseMessage:
                        hud.CloseMessage();
                        break;
                    case TutorialAction.ForceMove:
                        board.Locked = false;
                        board.ForceMove(s.from, s.to);
                        while (board.HasForcedMove) yield return null;
                        board.Locked = locked;
                        break;
                    case TutorialAction.HidePuffles:
                        for (int i = 0; i < stand.Count; i++) stand.Hide(i, true);
                        break;
                    case TutorialAction.ShowPuffle:
                        stand.Hide((int)s.amount, false);
                        Sounds.Play(Sound.LevelStart);
                        break;
                    case TutorialAction.SetPuffle:
                        stand.SetPuffle((int)s.amount, s.puffleId);
                        break;
                    case TutorialAction.ChargePuffle:
                        if (stand.PuffleAt(0) != null) stand.PuffleAt(0).SetCharge(s.amount);
                        break;
                    case TutorialAction.LockBoard:
                        locked = board.Locked = true;
                        break;
                    case TutorialAction.UnlockBoard:
                        locked = board.Locked = false;
                        break;
                }
            }
            board.Locked = false;
            running = false;
            while (!board.IsIdle) yield return null;
            while (hud.MessageShown && board.IsIdle) yield return null;
            talking = false;
            hud.CloseMessage();
        }
    }
}
