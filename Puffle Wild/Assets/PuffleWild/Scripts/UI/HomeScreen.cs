using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PuffleWild
{
    public class HomeScreen : GameScreen
    {
        const float ZoomTime = 0.5f;
        const float ButtonFade = 0.5f;
        const float DropTime = 0.5f;
        const float HandlerRise = 0.5f;
        const float HandlerStretch = 50f;
        const float HandlerBounce = 0.075f;
        const float PeekTime = 0.5f;

        [Serializable]
        class Piece
        {
            public RectTransform piece;
            public float delay;
            public Vector2 hidden;
            [NonSerialized] public Vector2 home;
        }

        [SerializeField] Button playButton;
        [SerializeField] Button collectionButton;
        [SerializeField] Button settingsButton;
        [SerializeField] Button quitButton;
        [SerializeField] RectTransform background;
        [SerializeField] GameObject[] foreground;
        [SerializeField] CanvasGroup[] cornerButtons;
        [SerializeField] Piece[] falling;
        [SerializeField] RectTransform handler;
        [SerializeField] RectTransform unicorn;
        [SerializeField] Piece[] peeking;

        RectTransform area;
        Vector2 handlerHome;
        Vector2 handlerSize;
        Vector2 unicornHome;

        protected override void Awake()
        {
            base.Awake();
            area = (RectTransform)transform;
            playButton.onClick.AddListener(flow.OpenMap);
            collectionButton.onClick.AddListener(() => flow.OpenCollection(this));
            settingsButton.onClick.AddListener(() => flow.OpenSettings(this));
            quitButton.onClick.AddListener(Application.Quit);
            quitButton.gameObject.SetActive(!Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer);
            foreach (Piece p in falling) p.home = p.piece.anchoredPosition;
            foreach (Piece p in peeking) p.home = p.piece.anchoredPosition;
            handlerHome = handler.anchoredPosition;
            handlerSize = handler.sizeDelta;
            unicornHome = unicorn.anchoredPosition;
        }

        public override void Show()
        {
            base.Show();
            Sounds.Music(Sounds.TitleMusic);
            StopAllCoroutines();
            StartCoroutine(Arrive());
        }

        IEnumerator Arrive()
        {
            float height = area.rect.height;
            foreach (GameObject g in foreground) g.SetActive(false);
            foreach (CanvasGroup c in cornerButtons) c.alpha = 0f;
            foreach (Piece p in falling) p.piece.anchoredPosition = p.home + Vector2.up * height;
            foreach (Piece p in peeking)
            {
                p.piece.anchoredPosition = p.home + Vector2.Scale(p.hidden, p.piece.rect.size);
                p.piece.gameObject.SetActive(false);
            }
            handler.sizeDelta = handlerSize;
            handler.anchoredPosition = handlerHome + Vector2.down * height;
            unicorn.anchoredPosition = unicornHome + Vector2.down * height;
            Sounds.Play(Sound.WindowOpen);
            yield return Tween.Run(ZoomTime, k => background.localScale = Vector3.one * Mathf.Lerp(2f, 1f, k));
            foreach (GameObject g in foreground) g.SetActive(true);
            foreach (Piece p in peeking) p.piece.gameObject.SetActive(true);
            yield return Tween.Run(ButtonFade, k => { foreach (CanvasGroup c in cornerButtons) c.alpha = Tween.EaseInOut(k); });
            Sounds.Play(Sound.LogoStinger);
            float last = 0f;
            foreach (Piece p in falling)
            {
                StartCoroutine(Fall(p, height));
                last = Mathf.Max(last, p.delay);
            }
            yield return new WaitForSeconds(last + DropTime);
            foreach (Piece p in peeking) StartCoroutine(Peek(p));
            yield return RaiseHandler(height);
        }

        IEnumerator Fall(Piece p, float height)
        {
            yield return new WaitForSeconds(p.delay);
            yield return Tween.Run(DropTime, k => p.piece.anchoredPosition = p.home + Vector2.up * height * (1f - Tween.Spring(k)));
        }

        IEnumerator Peek(Piece p)
        {
            Vector2 from = p.piece.anchoredPosition;
            yield return new WaitForSeconds(p.delay);
            yield return Tween.Run(PeekTime, k => p.piece.anchoredPosition = Vector2.Lerp(from, p.home, Tween.EaseInOut(k)));
        }

        IEnumerator RaiseHandler(float height)
        {
            yield return Tween.Run(HandlerRise, k =>
            {
                handler.anchoredPosition = handlerHome + Vector2.down * height * (1f - k);
                unicorn.anchoredPosition = unicornHome + Vector2.down * height * (1f - k);
            });
            yield return Tween.Run(HandlerBounce, Stretch);
            yield return Tween.Run(HandlerBounce, k => Stretch(1f - k));
        }

        void Stretch(float amount)
        {
            float more = HandlerStretch * amount;
            handler.sizeDelta = handlerSize + Vector2.up * more;
            handler.anchoredPosition = handlerHome + Vector2.up * more * 0.5f;
            unicorn.anchoredPosition = unicornHome + Vector2.up * more;
        }
    }
}
