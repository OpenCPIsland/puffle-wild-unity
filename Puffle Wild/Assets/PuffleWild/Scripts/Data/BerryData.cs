using UnityEngine;

namespace PuffleWild
{
    [CreateAssetMenu(menuName = "Puffle Wild/Berry")]
    public class BerryData : ScriptableObject
    {
        public BerryColor color;
        public GameObject prefab;
        public GameObject splat;
        public GameObject globule;
        public Color barColor = Color.white;
        public Sprite icon;
    }
}
