using System;
using UnityEngine;

namespace PuffleWild
{
    public enum MapNodeKind
    {
        Level, Gate, Portal
    }

    [Serializable]
    public class MapNodeData
    {
        public MapNodeKind kind;
        public LevelData level;
        public int leadsToZone;
        public Vector2 position;
        public float rotation;
        public int[] links = new int[0];
        public Vector2[] path = new Vector2[0];
    }

    [Serializable]
    public class MapPicture
    {
        public Sprite sprite;
        public Vector2 position;
        public Vector2 size;
        public bool inFront;
    }

    [Serializable]
    public class MapGlow
    {
        public Vector2 position;
        public float scale = 1f;
    }

    [Serializable]
    public class MapSound
    {
        public AudioClip clip;
        public bool footsteps;
        public Vector2 from;
        public Vector2 to;
        public Vector2 source;
        [Range(0f, 1f)] public float volume = 1f;

        public bool Contains(Vector2 p)
        {
            return p.x >= from.x && p.x <= to.x && p.y >= from.y && p.y <= to.y;
        }

        public float VolumeAt(Vector2 p)
        {
            if (!Contains(p)) return 0f;
            float x = Mathf.Max(Mathf.Abs(source.x - from.x), Mathf.Abs(source.x - to.x));
            float y = Mathf.Max(Mathf.Abs(source.y - from.y), Mathf.Abs(source.y - to.y));
            float reach = x * x + y * y;
            return reach <= 0f ? 0f : volume * (reach - (source - p).sqrMagnitude) / reach;
        }
    }

    [CreateAssetMenu(menuName = "Puffle Wild/Map")]
    public class MapData : ScriptableObject
    {
        public int zone = 1;
        public string nameKey;
        public Vector2 size = new Vector2(4096f, 2048f);
        public MapPicture[] pictures = new MapPicture[0];
        public MapNodeData[] nodes = new MapNodeData[0];
        public AudioClip mapMusic;
        public AudioClip levelMusic;
        public Sprite glow;
        public MapGlow[] glows = new MapGlow[0];
        public MapSound[] sounds = new MapSound[0];
    }
}
