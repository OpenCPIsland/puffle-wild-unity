using UnityEngine;
using UnityEngine.UI;

namespace PuffleWild
{
    public class ResetScreen : GameScreen
    {
        [SerializeField] Button yes;
        [SerializeField] Button no;

        protected override void Awake()
        {
            base.Awake();
            yes.onClick.AddListener(flow.ResetProgress);
            no.onClick.AddListener(Back);
        }

        public override void Back()
        {
            flow.CloseOverlay(this);
        }
    }
}
