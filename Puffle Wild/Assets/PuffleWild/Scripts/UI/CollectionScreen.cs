using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PuffleWild
{
    public class CollectionScreen : GameScreen
    {
        const float SlideTime = 0.25f;
        const float Gap = 5f;
        const float PortraitScale = 1.296f;
        const float PortraitBottom = -253f;

        [SerializeField] GameDatabase database;
        [SerializeField] PuffleFace cardPrefab;
        [SerializeField] RectTransform cardRoot;
        [SerializeField] RectTransform board;
        [SerializeField] RectTransform detail;
        [SerializeField] Button closeDetail;
        [SerializeField] GameObject closeBoard;
        [SerializeField] Image portrait;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text chargeText;
        [SerializeField] TMP_Text powerText;

        readonly List<PuffleFace> cards = new List<PuffleFace>();
        RectTransform area;
        int current = -1;

        protected override void Awake()
        {
            base.Awake();
            area = (RectTransform)transform;
            closeDetail.onClick.AddListener(CloseDetail);
        }

        public override void Show()
        {
            base.Show();
            SaveData.NewPuffle = false;
            if (cards.Count == 0) Build();
            current = -1;
            ShowCards();
            detail.gameObject.SetActive(false);
            closeBoard.SetActive(true);
            float hidden = -(area.rect.width + board.rect.width) * 0.5f;
            MoveTo(board, hidden);
            StopAllCoroutines();
            StartCoroutine(Slide(board, 0f));
        }

        void Build()
        {
            for (int i = 0; i < database.puffles.Length; i++)
            {
                int n = i;
                PuffleFace c = Instantiate(cardPrefab, cardRoot);
                c.name = database.puffles[i].name;
                c.Setup(database.puffles[i]);
                c.GetComponent<Button>().onClick.AddListener(() => Pick(n));
                cards.Add(c);
            }
        }

        void ShowCards()
        {
            for (int i = 0; i < cards.Count; i++) cards[i].Show(texts, SaveData.HasPuffle(database, database.puffles[i].id), i == current);
        }

        void Pick(int index)
        {
            PuffleData p = database.puffles[index];
            if (!SaveData.HasPuffle(database, p.id))
            {
                Sounds.Play(Sound.LevelLocked);
                return;
            }
            bool opening = current < 0;
            current = index;
            ShowCards();
            ShowPortrait(p.selectedIcon);
            nameText.text = texts.Get(p.nameKey).Trim();
            chargeText.text = texts.Get(p.chargeKey).Trim();
            powerText.text = texts.Get(p.powerKey).Trim().Replace("\n\n", "\n");
            if (!opening) return;
            Sounds.Play(Sound.WindowOpen);
            float half = area.rect.width * 0.5f, both = board.rect.width + Gap + detail.rect.width;
            float right = Mathf.Min(half - Gap, both * 0.5f);
            float detailX = right - detail.rect.width * 0.5f;
            detail.gameObject.SetActive(true);
            closeBoard.SetActive(false);
            StopAllCoroutines();
            MoveTo(detail, half + detail.rect.width * 0.5f);
            StartCoroutine(Slide(detail, detailX));
            StartCoroutine(Slide(board, detailX - (detail.rect.width + board.rect.width) * 0.5f - Gap));
        }

        void ShowPortrait(Sprite picture)
        {
            RectTransform place = portrait.rectTransform;
            portrait.sprite = picture;
            place.sizeDelta = picture.rect.size * PortraitScale;
            place.anchoredPosition = new Vector2(place.anchoredPosition.x, PortraitBottom + place.sizeDelta.y * 0.5f);
        }

        void CloseDetail()
        {
            current = -1;
            ShowCards();
            closeBoard.SetActive(true);
            Focus();
            StopAllCoroutines();
            StartCoroutine(Slide(board, 0f));
            StartCoroutine(HideDetail());
        }

        IEnumerator HideDetail()
        {
            yield return Slide(detail, (area.rect.width + detail.rect.width) * 0.5f);
            detail.gameObject.SetActive(false);
        }

        static void MoveTo(RectTransform piece, float x)
        {
            piece.anchoredPosition = new Vector2(x, piece.anchoredPosition.y);
        }

        static IEnumerator Slide(RectTransform piece, float x)
        {
            float from = piece.anchoredPosition.x;
            yield return Tween.Run(SlideTime, k => MoveTo(piece, Mathf.Lerp(from, x, Tween.EaseInOut(k))));
        }

        public override void Back()
        {
            if (current >= 0) CloseDetail();
            else flow.CloseOverlay(this);
        }
    }
}
