using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PuffleWild
{
    public class ResultScreen : GameScreen
    {
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text reason;
        [SerializeField] TMP_Text scoreText;
        [SerializeField] GameObject[] wonStars;
        [SerializeField] GameObject[] lostStars;
        [SerializeField] Button closeButton;
        [SerializeField] Button replayButton;
        [SerializeField] string[] winKeys;
        [SerializeField] string loseKey;
        [SerializeField] string scoreKey;
        [SerializeField] string berriesKey;
        [SerializeField] string snowKey;

        protected override void Awake()
        {
            base.Awake();
            closeButton.onClick.AddListener(Back);
            replayButton.onClick.AddListener(flow.ReplayLevel);
        }

        public void Open(MatchResult r)
        {
            title.text = texts.Get(r.won ? winKeys[Mathf.Clamp(r.stars - 1, 0, winKeys.Length - 1)] : loseKey).Trim();
            reason.gameObject.SetActive(!r.won);
            reason.text = texts.Get(r.reason == LoseReason.Berries ? berriesKey : r.reason == LoseReason.Snow ? snowKey : scoreKey).Trim();
            foreach (GameObject g in wonStars) g.SetActive(false);
            foreach (GameObject g in lostStars) g.SetActive(true);
            scoreText.text = "0";
            StartCoroutine(Count(r));
        }

        IEnumerator Count(MatchResult r)
        {
            yield return new WaitForSecondsRealtime(0.4f);
            int shown = 0;
            float time = 0f;
            while (time < 1.2f)
            {
                time += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(time / 1.2f);
                scoreText.text = Mathf.RoundToInt(r.score * k).ToString("N0");
                while (shown < r.stars && k >= (shown + 1) / 3.2f)
                {
                    lostStars[shown].SetActive(false);
                    wonStars[shown].SetActive(true);
                    StartCoroutine(Pop(wonStars[shown].transform));
                    Sounds.Play(Sound.StarEarned);
                    shown++;
                }
                yield return null;
            }
            scoreText.text = r.score.ToString("N0");
        }

        IEnumerator Pop(Transform t)
        {
            yield return Tween.Run(0.35f, k => t.localScale = Vector3.one * Mathf.Lerp(1.8f, 1f, Tween.EaseOut(k)));
        }

        public override void Back()
        {
            flow.LeaveResult();
        }
    }
}
