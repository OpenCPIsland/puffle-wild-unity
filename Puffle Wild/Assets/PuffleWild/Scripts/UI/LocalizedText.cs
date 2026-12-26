using TMPro;
using UnityEngine;

namespace PuffleWild
{
    [RequireComponent(typeof(TMP_Text))]
    public class LocalizedText : MonoBehaviour
    {
        [SerializeField] TextTable texts;
        [SerializeField] string key;

        void OnEnable()
        {
            Refresh();
        }

        public void SetKey(string value)
        {
            key = value;
            Refresh();
        }

        public void Refresh()
        {
            GetComponent<TMP_Text>().text = texts.Get(key);
        }
    }
}
