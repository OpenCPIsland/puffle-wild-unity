using System;
using UnityEngine;

namespace PuffleWild
{
    [Serializable]
    public struct BerryGoal
    {
        public BerryColor color;
        [Min(0)] public int amount;
    }

    [CreateAssetMenu(menuName = "Puffle Wild/Level")]
    public class LevelData : ScriptableObject
    {
        [Header("Level")]
        public int zone = 1;
        public int number = 1;
        public bool bonus;
        public int givesPuffle = -1;
        [Tooltip("Adds the Keep Earning message after the My Puffles one.")]
        public bool lastChallenge;
        [Tooltip("On: Congratulations and the messages play on every win. Off: only the first time.")]
        public bool celebrateEveryWin;

        [Header("Limits (0 = not used)")]
        [Min(0)] public int moves = 20;
        [Min(0)] public int seconds;

        [Header("Goals")]
        [Min(0)] public int scoreGoal = 500;
        [Min(0)] public int star1 = 500;
        [Min(0)] public int star2 = 900;
        [Min(0)] public int star3 = 1300;
        public bool clearSnow;
        public BerryGoal[] berryGoals = new BerryGoal[0];

        [Header("Board (top row first)")]
        [Range(3, 9)] public int width = 8;
        [Range(3, 8)] public int height = 6;
        public BerryColor[] colors = new BerryColor[0];
        public BerryColor[] berries = new BerryColor[0];
        public BerryPower[] powers = new BerryPower[0];
        public TileFlags[] tiles = new TileFlags[0];

        [Header("Tutorial (optional)")]
        public LevelScript script;

        public bool HasTimer => seconds > 0;
        public bool PicksPuffles => zone != 1 || bonus || number > 5;
        public string Key => zone + "-" + (bonus ? "B" : "") + number;
    }
}
