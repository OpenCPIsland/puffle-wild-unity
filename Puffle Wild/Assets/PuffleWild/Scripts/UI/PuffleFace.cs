using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PuffleWild
{
    public class PuffleFace : MonoBehaviour
    {
        [SerializeField] Image picture;
        [SerializeField] TMP_Text label;

        PuffleData data;

        public void Setup(PuffleData puffle)
        {
            data = puffle;
        }

        public void Show(TextTable texts, bool available, bool selected)
        {
            label.text = texts.Get(data.nameKey).Trim();
            picture.sprite = !available ? data.lockedIcon : selected ? data.selectedIcon : data.icon;
        }
    }
}
