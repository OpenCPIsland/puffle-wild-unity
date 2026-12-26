using UnityEngine;
using UnityEngine.UI;

namespace PuffleWild
{
    public class HelpScreen : GameScreen
    {
        [SerializeField] GameObject[] pages;
        [SerializeField] Button next;
        [SerializeField] Button previous;

        int page;

        protected override void Awake()
        {
            base.Awake();
            next.onClick.AddListener(() => Turn(1));
            previous.onClick.AddListener(() => Turn(-1));
        }

        public override void Show()
        {
            base.Show();
            page = 0;
            Turn(0);
        }

        void Turn(int by)
        {
            page = Mathf.Clamp(page + by, 0, pages.Length - 1);
            for (int i = 0; i < pages.Length; i++) pages[i].SetActive(i == page);
            previous.gameObject.SetActive(page > 0);
            next.gameObject.SetActive(page < pages.Length - 1);
        }

        public override void Back()
        {
            flow.CloseOverlay(this);
        }
    }
}
