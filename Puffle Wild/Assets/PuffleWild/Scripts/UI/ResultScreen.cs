using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PuffleWild
{
    public class ResultScreen : GameScreen
    {
        const float StarDelay = 0.4f;
        const float StarSpin = 0.29f;
        const float StarSettle = 0.33f;
        const float StarSize = 1.2f;
        const float TrophySpace = 51f;
        const float FoundDelay = 0.3f;
        const float FoundPop = 0.35f;

        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text reason;
        [SerializeField] TMP_Text scoreText;
        [SerializeField] RectTransform trophy;
        [SerializeField] GameObject[] wonStars;
        [SerializeField] GameObject[] lostStars;
        [SerializeField] Button closeButton;
        [SerializeField] Image closeFace;
        [SerializeField] Sprite wonFace;
        [SerializeField] Sprite wonFaceDown;
        [SerializeField] Sprite lostFace;
        [SerializeField] Sprite lostFaceDown;
        [SerializeField] Button replayButton;
        [SerializeField] RectTransform found;
        [SerializeField] Image foundPortrait;
        [SerializeField] TMP_Text foundText;
        [SerializeField] string foundKey;
        [SerializeField] string[] winKeys;
        [SerializeField] string loseKey;
        [SerializeField] string scoreKey;
        [SerializeField] string berriesKey;
        [SerializeField] string snowKey;

        float middle;
        Quaternion[] turned;

        protected override void Awake()
        {
            base.Awake();
            middle = ((RectTransform)title.transform).anchoredPosition.x;
            turned = System.Array.ConvertAll(wonStars, g => g.transform.localRotation);
            closeButton.onClick.AddListener(Back);
            replayButton.onClick.AddListener(flow.ReplayLevel);
        }

        public void Open(MatchResult r, PuffleData puffle)
        {
            title.text = texts.Get(r.won ? winKeys[Mathf.Clamp(r.stars - 1, 0, winKeys.Length - 1)] : loseKey).Trim();
            reason.gameObject.SetActive(!r.won);
            reason.text = texts.Get(r.reason == LoseReason.Berries ? berriesKey : r.reason == LoseReason.Snow ? snowKey : scoreKey).Trim();
            foreach (GameObject g in wonStars) g.SetActive(false);
            foreach (GameObject g in lostStars) g.SetActive(true);
            closeFace.sprite = r.won ? wonFace : lostFace;
            SpriteState state = closeButton.spriteState;
            state.pressedSprite = r.won ? wonFaceDown : lostFaceDown;
            closeButton.spriteState = state;
            ShowScore(r.score);
            found.gameObject.SetActive(false);
            StartCoroutine(Celebrate(r.stars, puffle));
        }

        void ShowScore(int score)
        {
            scoreText.text = score.ToString("N0");
            RectTransform words = scoreText.rectTransform;
            float wide = scoreText.GetPreferredValues(scoreText.text).x;
            float left = middle - (TrophySpace + wide) * 0.5f;
            trophy.anchoredPosition = new Vector2(left + trophy.sizeDelta.x * 0.5f, trophy.anchoredPosition.y);
            words.sizeDelta = new Vector2(wide + 4f, words.sizeDelta.y);
            words.anchoredPosition = new Vector2(left + TrophySpace + wide * 0.5f, words.anchoredPosition.y);
        }

        IEnumerator Celebrate(int stars, PuffleData puffle)
        {
            yield return ShowStars(stars);
            if (puffle == null) yield break;
            yield return new WaitForSeconds(FoundDelay);
            foundPortrait.sprite = puffle.portrait;
            foundText.text = string.Format(texts.Get(foundKey), texts.Get(puffle.nameKey).Trim());
            found.localScale = Vector3.zero;
            found.gameObject.SetActive(true);
            Sounds.Play(Sound.Congratulations);
            yield return Tween.Run(FoundPop, k => found.localScale = Vector3.one * Tween.Bounce(k));
        }

        IEnumerator ShowStars(int count)
        {
            yield return new WaitForSeconds(StarDelay);
            for (int i = 0; i < count; i++)
            {
                Transform t = wonStars[i].transform;
                Quaternion home = turned[i];
                Sounds.Play(Sound.StarEarned);
                t.localScale = Vector3.zero;
                wonStars[i].SetActive(true);
                yield return Tween.Run(StarSpin, k =>
                {
                    t.localScale = Vector3.one * StarSize * Tween.EaseInOut(k);
                    t.localRotation = home * Quaternion.Euler(0f, 0f, 90f * (1f - Tween.EaseInOut(k)));
                });
                lostStars[i].SetActive(false);
                yield return Tween.Run(StarSettle, k => t.localScale = Vector3.one * Mathf.Lerp(StarSize, 1f, Tween.EaseInOut(k)));
            }
        }

        public override void Back()
        {
            flow.LeaveResult();
        }
    }
}
