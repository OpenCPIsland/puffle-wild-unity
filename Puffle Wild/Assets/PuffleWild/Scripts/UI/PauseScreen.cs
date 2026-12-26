using UnityEngine;
using UnityEngine.UI;

namespace PuffleWild
{
    public class PauseScreen : GameScreen
    {
        [SerializeField] Button quitButton;
        [SerializeField] Button resumeButton;

        protected override void Awake()
        {
            base.Awake();
            quitButton.onClick.AddListener(flow.QuitLevel);
            resumeButton.onClick.AddListener(Back);
        }

        public override void Back()
        {
            flow.ResumeLevel();
        }
    }
}
