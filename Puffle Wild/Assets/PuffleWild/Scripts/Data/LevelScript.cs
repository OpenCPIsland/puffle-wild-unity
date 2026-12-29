using System;
using UnityEngine;

namespace PuffleWild
{
    public enum TutorialAction
    {
        WaitForGoals, WaitSeconds, WaitForBoard, WaitForPuffleToEat, WaitForPower,
        ShowMessage, CloseMessage, ForceMove, HidePuffles, ShowPuffle, SetPuffle,
        LockBoard, UnlockBoard, ChargePuffle, ShowMessageAndWait
    }

    public enum HandlerPose
    {
        Puffles, Rocks, BluePuffle, Pointing, Berries, Goal
    }

    [Serializable]
    public class TutorialStep
    {
        public TutorialAction action;
        public string textKey;
        public HandlerPose pose;
        public float amount;
        public int puffleId;
        public Vector2Int from;
        public Vector2Int to;
        public Vector2Int[] highlight = new Vector2Int[0];
    }

    [CreateAssetMenu(menuName = "Puffle Wild/Tutorial")]
    public class LevelScript : ScriptableObject
    {
        public TutorialStep[] steps = new TutorialStep[0];
    }
}
