using System;
using System.Collections.Generic;
using UnityEngine;

namespace PuffleWild
{
    [CreateAssetMenu(menuName = "Puffle Wild/Text Table")]
    public class TextTable : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string key;
            [TextArea] public string[] texts = new string[0];
        }

        public string[] languages = { "English" };
        public SystemLanguage[] systemLanguages = { SystemLanguage.English };
        public Entry[] entries = new Entry[0];

        [NonSerialized] Dictionary<string, Entry> lookup;

        public int Current
        {
            get
            {
                int chosen = SaveData.Language;
                if (chosen < 0) chosen = Array.IndexOf(systemLanguages, Application.systemLanguage);
                return chosen < 0 || chosen >= languages.Length ? 0 : chosen;
            }
        }

        public string Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            if (lookup == null || lookup.Count != entries.Length)
            {
                lookup = new Dictionary<string, Entry>();
                foreach (Entry e in entries) lookup[e.key] = e;
            }
            if (!lookup.TryGetValue(key, out Entry found)) return key;
            int i = Current;
            string s = i < found.texts.Length ? found.texts[i] : "";
            return string.IsNullOrEmpty(s) ? found.texts[0] : s;
        }
    }
}
