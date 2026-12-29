using UnityEngine;
using UnityEngine.UI;

namespace PuffleWild
{
    public class HelpScreen : GameScreen
    {
        [SerializeField] GameObject[] pages;
        [SerializeField] GameObject[] powerPages;
        [SerializeField] Button next;
        [SerializeField] Button previous;

        GameObject[] shown;
        int page;

        protected override void Awake()
        {
            base.Awake();
            next.onClick.AddListener(() => Turn(1));
            previous.onClick.AddListener(() => Turn(-1));
        }

        public void Open(bool powers)
        {
            foreach (GameObject g in shown ?? (powers ? pages : powerPages)) g.SetActive(false);
            shown = powers ? powerPages : pages;
            page = 0;
            Show();
            Turn(0);
        }

        void Turn(int by)
        {
            page = Mathf.Clamp(page + by, 0, shown.Length - 1);
            for (int i = 0; i < shown.Length; i++) shown[i].SetActive(i == page);
            previous.gameObject.SetActive(page > 0);
            next.gameObject.SetActive(page < shown.Length - 1);
        }

        public override void Back()
        {
            flow.CloseOverlay(this);
        }
    }
}
