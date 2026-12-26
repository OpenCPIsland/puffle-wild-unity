using System.Collections.Generic;
using UnityEngine;

namespace PuffleWild
{
    [CreateAssetMenu(menuName = "Puffle Wild/Game Database")]
    public class GameDatabase : ScriptableObject
    {
        public MapData[] maps = new MapData[0];
        public LevelData[] levels = new LevelData[0];
        public PuffleData[] puffles = new PuffleData[0];
        public BerryData[] berries = new BerryData[0];

        [Header("Berry Glows")]
        public GameObject rowGlow;
        public GameObject columnGlow;
        public GameObject areaGlow;

        [Header("Effects")]
        public GameObject lineEffect;
        public GameObject zapEffect;
        public GameObject muzzleEffect;
        public GameObject impactEffect;
        public GameObject crossEffect;
        public GameObject madeSpecialEffect;
        public GameObject hintEffect;
        public GameObject chargeSparkle;
        public PowerText powerText;

        public BerryData Berry(BerryColor color)
        {
            foreach (BerryData b in berries) if (b.color == color) return b;
            return berries.Length > 0 ? berries[0] : null;
        }

        public PuffleData Puffle(int id)
        {
            foreach (PuffleData p in puffles) if (p.id == id) return p;
            return null;
        }

        public LevelData Level(int zone, int number, bool bonus)
        {
            foreach (LevelData l in levels) if (l.zone == zone && l.number == number && l.bonus == bonus) return l;
            return null;
        }

        public GameObject GlowFor(BerryPower power)
        {
            switch (power)
            {
                case BerryPower.Row: return rowGlow;
                case BerryPower.Column: return columnGlow;
                case BerryPower.Area: return areaGlow;
                default: return null;
            }
        }

        public IEnumerable<LevelData> LevelsIn(int zone)
        {
            foreach (LevelData l in levels) if (l.zone == zone) yield return l;
        }
    }
}
