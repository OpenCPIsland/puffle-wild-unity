using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PuffleWild
{
    public class HandlerTalk : MonoBehaviour
    {
        const float RiseTime = 0.542f;
        const float SettleTime = 0.33f;
        const float LiftTime = 0.125f;
        const float Overshoot = 0.03f;
        const float CloseButtonDelay = 1f;
        const float CloseButtonTime = 0.29f;
        const float BubbleHeight = 250f;
        const int BubbleLines = 4;

        [Serializable]
        class Part
        {
            public RectTransform piece;
            public float overshoot = Overshoot;
            public float delay;
            [NonSerialized] public Vector2 home;
        }

        [Serializable]
        class Pose
        {
            public HandlerPose pose;
            public GameObject root;
            public Part[] parts;
        }

        [SerializeField] RectTransform mover;
        [SerializeField] Pose[] poses;
        [SerializeField] RectTransform speech;
        [SerializeField] RectTransform bubble;
        [SerializeField] TMP_Text words;
        [SerializeField] Button closeButton;
        [SerializeField] CanvasGroup closeLook;
        [SerializeField] Button tapCatcher;

        RectTransform area;
        float closeHeight;
        bool ready;

        public bool IsOpen { get; private set; }
        public bool IsShowing => gameObject.activeSelf;
        public bool WaitsForTap => tapCatcher.gameObject.activeSelf;

        void Prepare()
        {
            if (ready) return;
            ready = true;
            area = (RectTransform)transform;
            closeHeight = ((RectTransform)closeButton.transform).anchoredPosition.y;
            foreach (Pose p in poses)
                foreach (Part t in p.parts) t.home = t.piece.anchoredPosition;
            closeButton.onClick.AddListener(Close);
            tapCatcher.onClick.AddListener(Close);
        }

        public void Open(HandlerPose pose, string text, bool needsTap)
        {
            Prepare();
            gameObject.SetActive(true);
            StopAllCoroutines();
            IsOpen = true;
            mover.anchoredPosition = Vector2.zero;
            words.text = text.Trim();
            words.ForceMeshUpdate();
            float cut = BubbleHeight * 0.06f * Mathf.Max(0, BubbleLines + 1 - words.textInfo.lineCount);
            bubble.sizeDelta = new Vector2(bubble.sizeDelta.x, BubbleHeight - cut);
            RectTransform x = (RectTransform)closeButton.transform;
            x.anchoredPosition = new Vector2(x.anchoredPosition.x, closeHeight - cut * 0.5f);
            closeButton.gameObject.SetActive(false);
            tapCatcher.gameObject.SetActive(needsTap);
            if (needsTap) tapCatcher.Select();
            foreach (Pose p in poses)
            {
                p.root.SetActive(p.pose == pose);
                if (p.pose != pose) continue;
                foreach (Part t in p.parts) StartCoroutine(Rise(t.piece, t.home, -t.piece.rect.height * 0.5f, t.overshoot, t.delay));
            }
            StartCoroutine(ShowSpeech());
            Sounds.Play(Sound.HandlerUp);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            closeButton.interactable = false;
            tapCatcher.gameObject.SetActive(false);
            Sounds.Play(Sound.HandlerDown);
            StartCoroutine(Drop());
        }

        public void Clear()
        {
            IsOpen = false;
            StopAllCoroutines();
            gameObject.SetActive(false);
        }

        void OnDisable()
        {
            IsOpen = false;
        }

        IEnumerator Rise(RectTransform piece, Vector2 home, float below, float overshoot, float delay)
        {
            Vector2 low = new Vector2(home.x, below), high = home + Vector2.up * overshoot * area.rect.height;
            piece.anchoredPosition = low;
            if (delay > 0f) yield return new WaitForSeconds(delay);
            yield return Tween.Run(RiseTime, k => piece.anchoredPosition = Vector2.Lerp(low, high, Tween.EaseInOut(k)));
            yield return Tween.Run(SettleTime, k => piece.anchoredPosition = Vector2.Lerp(high, home, Tween.EaseInOut(k)));
        }

        IEnumerator ShowSpeech()
        {
            yield return Rise(speech, Vector2.zero, -area.rect.height, Overshoot, 0f);
            closeButton.gameObject.SetActive(true);
            closeButton.interactable = true;
            closeLook.alpha = 0f;
            yield return new WaitForSeconds(CloseButtonDelay);
            yield return Tween.Run(CloseButtonTime, k =>
            {
                closeLook.alpha = k;
                closeLook.transform.localScale = Vector3.one * Tween.EaseInOut(k);
            });
        }

        IEnumerator Drop()
        {
            Vector2 high = Vector2.up * Overshoot * area.rect.height, low = Vector2.down * area.rect.height;
            Vector2 from = mover.anchoredPosition;
            yield return Tween.Run(LiftTime, k => mover.anchoredPosition = Vector2.Lerp(from, high, Tween.EaseInOut(k)));
            yield return Tween.Run(RiseTime, k => mover.anchoredPosition = Vector2.Lerp(high, low, Tween.EaseInOut(k)));
            gameObject.SetActive(false);
        }
    }
}
