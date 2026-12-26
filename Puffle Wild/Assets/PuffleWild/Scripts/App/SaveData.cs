using UnityEngine;

namespace PuffleWild
{
    public static class SaveData
    {
        const string Prefix = "PuffleWild.Progress.";

        public static bool SoundOn
        {
            get => PlayerPrefs.GetInt(Prefix + "Sound", 1) == 1;
            set => Set("Sound", value ? 1 : 0);
        }

        public static bool MusicOn
        {
            get => PlayerPrefs.GetInt(Prefix + "Music", 1) == 1;
            set => Set("Music", value ? 1 : 0);
        }

        public static int Language
        {
            get => PlayerPrefs.GetInt(Prefix + "Language", -1);
            set => Set("Language", value);
        }

        public static int LastZone
        {
            get => PlayerPrefs.GetInt(Prefix + "Zone", 1);
            set => Set("Zone", value);
        }

        public static string LastLevel(int zone)
        {
            return PlayerPrefs.GetString(Prefix + "Level." + zone, "");
        }

        public static void SetLastLevel(LevelData level)
        {
            PlayerPrefs.SetString(Prefix + "Level." + level.zone, level.Key);
            PlayerPrefs.Save();
        }

        public static int Stars(LevelData level)
        {
            return PlayerPrefs.GetInt(Prefix + "Stars." + level.Key, 0);
        }

        public static int BestScore(LevelData level)
        {
            return PlayerPrefs.GetInt(Prefix + "Score." + level.Key, 0);
        }

        public static bool Record(LevelData level, int stars, int score)
        {
            bool better = stars > Stars(level);
            if (better) PlayerPrefs.SetInt(Prefix + "Stars." + level.Key, stars);
            if (score > BestScore(level)) PlayerPrefs.SetInt(Prefix + "Score." + level.Key, score);
            PlayerPrefs.Save();
            return better;
        }

        public static int Slot(int slot, int fallback)
        {
            return PlayerPrefs.GetInt(Prefix + "Slot." + slot, fallback);
        }

        public static void SetSlot(int slot, int puffle)
        {
            Set("Slot." + slot, puffle);
        }

        public static bool HasPuffle(GameDatabase database, int puffle)
        {
            foreach (LevelData l in database.levels) if (l.givesPuffle == puffle) return Stars(l) > 0;
            return true;
        }

        public static int TotalStars(GameDatabase database)
        {
            int n = 0;
            foreach (LevelData l in database.levels) n += Stars(l);
            return n;
        }

        public static void ResetProgress(GameDatabase database)
        {
            foreach (LevelData l in database.levels)
            {
                PlayerPrefs.DeleteKey(Prefix + "Stars." + l.Key);
                PlayerPrefs.DeleteKey(Prefix + "Score." + l.Key);
            }
            foreach (MapData m in database.maps) PlayerPrefs.DeleteKey(Prefix + "Level." + m.zone);
            for (int i = 0; i < 3; i++) PlayerPrefs.DeleteKey(Prefix + "Slot." + i);
            PlayerPrefs.DeleteKey(Prefix + "Zone");
            PlayerPrefs.Save();
        }

        static void Set(string key, int value)
        {
            PlayerPrefs.SetInt(Prefix + key, value);
            PlayerPrefs.Save();
        }
    }
}
