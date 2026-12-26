using UnityEngine;
using UnityEngine.UI;

namespace PuffleWild
{
    public class PauseButton : MonoBehaviour
    {
        [SerializeField] GameFlow flow;
        [SerializeField] Button button;

        void Awake()
        {
            button.onClick.AddListener(flow.PauseLevel);
        }
    }
}
