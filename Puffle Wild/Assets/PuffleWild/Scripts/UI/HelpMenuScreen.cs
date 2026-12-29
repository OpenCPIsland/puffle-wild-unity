using UnityEngine;
using UnityEngine.UI;

namespace PuffleWild
{
    public class HelpMenuScreen : GameScreen
    {
        [SerializeField] Button howToPlay;
        [SerializeField] Button powerUps;
        [SerializeField] Button settings;

        protected override void Awake()
        {
            base.Awake();
            howToPlay.onClick.AddListener(() => flow.OpenHelp(false));
            powerUps.onClick.AddListener(() => flow.OpenHelp(true));
            settings.onClick.AddListener(() => flow.OpenSettings(this));
        }

        public override void Back()
        {
            flow.ResumeLevel();
        }
    }
}
