using UnityEngine;
using UnityEngine.UI;

namespace PuffleWild
{
    public class PauseButton : MonoBehaviour
    {
        [SerializeField] GameFlow flow;
        [SerializeField] Button button;
        [SerializeField] bool help;

        void Awake()
        {
            if (help) button.onClick.AddListener(flow.OpenHelpMenu);
            else button.onClick.AddListener(flow.PauseLevel);
        }
    }
}
