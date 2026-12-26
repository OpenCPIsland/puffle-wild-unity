using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PuffleWild
{
    public class MatchHud : MonoBehaviour
    {
        [Serializable]
        class GoalItem
        {
            public GameObject root;
            public Image icon;
            public TMP_Text amount;
            [NonSerialized] public BerryColor color;
        }

        const float PraiseTime = 0.5f;
        const float ReshuffleTime = 1.25f;
        const float LogoSize = 1.5f;
        const float PraiseHeight = -38.8f;
        const float GoalSize = 1.3f;
        const float GoalSpacing = 70f;
        const float GrowTime = 0.3f;
        const float ShrinkTime = 0.4f;
        const float ScoreGlow = 1.35f;
        const float SnowGlow = 1.17f;
        const float BerryGlow = 2.025f;

        [SerializeField] GameDatabase database;
        [SerializeField] TextTable texts;
        [SerializeField] Camera view;
        [SerializeField] TMP_Text scoreText;
        [SerializeField] TMP_Text goalText;
        [SerializeField] GoalItem[] goalItems;
        [SerializeField] Sprite snowIcon;
        [SerializeField] RectTransform goalGlow;
        [SerializeField] Image ratingFill;
        [SerializeField] Image[] starImages;
        [SerializeField] Sprite starOn;
        [SerializeField] Sprite starOff;
        [SerializeField] TMP_Text limitText;
        [SerializeField] Image limitIcon;
        [SerializeField] Sprite movesIcon;
        [SerializeField] Sprite timeIcon;
        [SerializeField] Color limitColor = Color.white;
        [SerializeField] Color warningColor = Color.red;
        [SerializeField] Image praise;
        [SerializeField] Sprite[] praiseSprites;
        [SerializeField] Sprite logoSprite;
        [SerializeField] Sprite reshuffleSprite;
        [SerializeField] TMP_Text floatPrefab;
        [SerializeField] RectTransform floatRoot;
        [SerializeField] HandlerTalk talk;
        [SerializeField] string goalMetKey;
        [SerializeField] string chargedKey;

        LevelData level;
        int shownScore;
        int realScore;
        Coroutine praising;

        public bool MessageShown => talk.IsOpen;
        public bool MessageBlocks => talk.IsOpen && talk.WaitsForTap;

        public void Setup(LevelData data)
        {
            level = data;
            shownScore = realScore = 0;
            scoreText.text = "0";
            praise.gameObject.SetActive(false);
            talk.Clear();
            goalGlow.gameObject.SetActive(false);
            goalText.rectTransform.localScale = Vector3.one;
            foreach (GoalItem g in goalItems) g.root.transform.localScale = Vector3.one;
            foreach (Transform t in floatRoot) Destroy(t.gameObject);
            bool counts = data.berryGoals.Length > 0;
            goalText.gameObject.SetActive(!counts && !data.clearSnow);
            goalText.text = data.scoreGoal.ToString("N0");
            for (int i = 0; i < goalItems.Length; i++)
            {
                GoalItem g = goalItems[i];
                bool berry = counts && i < data.berryGoals.Length;
                bool snow = !counts && data.clearSnow && i == 0;
                g.root.SetActive(berry || snow);
                RectTransform place = (RectTransform)g.root.transform;
                place.anchoredPosition = new Vector2(goalText.rectTransform.anchoredPosition.x + (i - (counts ? data.berryGoals.Length - 1 : 0) * 0.5f) * GoalSpacing, place.anchoredPosition.y);
                g.color = berry ? data.berryGoals[i].color : BerryColor.None;
                if (berry)
                {
                    g.icon.sprite = database.Berry(g.color).icon;
                    g.amount.text = data.berryGoals[i].amount.ToString();
                }
                if (snow)
                {
                    g.icon.sprite = snowIcon;
                    int n = 0;
                    foreach (TileFlags f in data.tiles) if ((f & (TileFlags.Ice | TileFlags.ThickIce)) != 0) n++;
                    g.amount.text = n.ToString();
                }
            }
            ShowStars(0);
            ratingFill.fillAmount = 0f;
        }

        public void ShowScore(int score)
        {
            realScore = score;
        }

        public void ShowStars(int count)
        {
            for (int i = 0; i < starImages.Length; i++)
            {
                bool on = i < count;
                if (on && starImages[i].sprite != starOn) StartCoroutine(PopStar(starImages[i].rectTransform));
                starImages[i].sprite = on ? starOn : starOff;
            }
        }

        IEnumerator PopStar(RectTransform star)
        {
            yield return Tween.Run(0.4f, k => star.localScale = Vector3.one * (1f + Mathf.Sin(k * Mathf.PI) * 0.7f));
        }

        public void ShowLimit(int moves, float seconds, bool timed)
        {
            limitIcon.sprite = timed ? timeIcon : movesIcon;
            int left = timed ? Mathf.CeilToInt(seconds) : moves;
            limitText.text = timed ? left / 60 + ":" + (left % 60).ToString("00") : left.ToString();
            limitText.color = (timed ? left <= 10 : left < 6) ? warningColor : limitColor;
        }

        public void ShowBerryGoal(BerryColor color, int left)
        {
            foreach (GoalItem g in goalItems) if (g.color == color && g.root.activeSelf) g.amount.text = left.ToString();
        }

        public void ShowSnow(int left)
        {
            if (level != null && level.berryGoals.Length == 0 && level.clearSnow) goalItems[0].amount.text = left.ToString();
        }

        void Update()
        {
            if (level == null) return;
            if (shownScore != realScore)
            {
                int step = Mathf.Max(5, Mathf.CeilToInt((realScore - shownScore) * Time.deltaTime * 6f));
                shownScore = Mathf.Min(realScore, shownScore + step);
                scoreText.text = shownScore.ToString("N0");
            }
            float full = Mathf.Max(1, level.star3);
            float third = 1f / 3f, k;
            if (shownScore <= level.star1) k = third * shownScore / Mathf.Max(1, level.star1);
            else if (shownScore <= level.star2) k = third + third * (shownScore - level.star1) / Mathf.Max(1, level.star2 - level.star1);
            else k = 2f * third + third * (shownScore - level.star2) / Mathf.Max(1f, full - level.star2);
            ratingFill.fillAmount = Mathf.Clamp01(k);
        }

        public IEnumerator HighlightGoals()
        {
            goalGlow.gameObject.SetActive(true);
            if (goalText.gameObject.activeSelf) yield return Highlight(goalText.rectTransform, ScoreGlow);
            foreach (GoalItem g in goalItems)
                if (g.root.activeSelf) yield return Highlight((RectTransform)g.root.transform, g.color == BerryColor.None ? SnowGlow : BerryGlow);
            goalGlow.gameObject.SetActive(false);
        }

        IEnumerator Highlight(RectTransform goal, float glow)
        {
            Sounds.Play(Sound.GoalShown);
            goalGlow.anchoredPosition = goal.anchoredPosition;
            yield return Tween.Run(GrowTime, k => Enlarge(goal, glow, Tween.EaseOut(k)));
            yield return Tween.Run(ShrinkTime, k => Enlarge(goal, glow, 1f - Tween.EaseOut(k)));
        }

        void Enlarge(RectTransform goal, float glow, float amount)
        {
            goal.localScale = Vector3.one * Mathf.Lerp(1f, GoalSize, amount);
            goalGlow.localScale = Vector3.one * glow * amount;
        }

        public void FloatPoints(int points, Vector3 where)
        {
            StartCoroutine(Rise(points.ToString(), where, 24f));
        }

        public void FloatBonus(string text)
        {
            StartCoroutine(Rise(text, limitText.transform.position, 60f, true));
        }

        IEnumerator Rise(string text, Vector3 where, float size, bool onScreen = false)
        {
            TMP_Text t = Instantiate(floatPrefab, floatRoot);
            t.text = text;
            t.fontSize = size;
            RectTransform r = t.rectTransform;
            if (onScreen) r.position = where;
            else
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(floatRoot, view.WorldToScreenPoint(where), null, out Vector2 p);
                r.anchoredPosition = p;
            }
            Vector2 from = r.anchoredPosition;
            yield return Tween.Run(0.9f, k =>
            {
                if (t == null) return;
                r.anchoredPosition = from + Vector2.up * 45f * Tween.EaseOut(k);
                t.alpha = 1f - Mathf.Clamp01((k - 0.6f) / 0.4f);
            });
            if (t != null) Destroy(t.gameObject);
        }

        public void Praise(int berries)
        {
            if (berries < 0) Announce(reshuffleSprite, 1f, ReshuffleTime);
            else
            {
                Announce(praiseSprites[berries >= 60 ? 4 : berries >= 45 ? 3 : berries >= 30 ? 2 : berries >= 20 ? 1 : 0], 1f, PraiseTime);
                Sounds.Play(Sound.Praise);
            }
        }

        public void ShowLogo() => Announce(logoSprite, LogoSize, PraiseTime);

        void Announce(Sprite s, float size, float time)
        {
            if (praising != null) StopCoroutine(praising);
            praising = StartCoroutine(ShowPraise(s, size, time));
        }

        IEnumerator ShowPraise(Sprite s, float size, float time)
        {
            praise.sprite = s;
            praise.SetNativeSize();
            RectTransform r = praise.rectTransform;
            praise.gameObject.SetActive(true);
            float tall = r.rect.height * size, home = PraiseHeight + tall * 0.25f, x = r.anchoredPosition.x;
            yield return Tween.Run(time, k =>
            {
                praise.color = new Color(1f, 1f, 1f, k);
                r.localScale = Vector3.one * (k * size);
                r.anchoredPosition = new Vector2(x, home + tall * 1.5f * (1f - k));
            });
            yield return Tween.Run(time, k =>
            {
                praise.color = new Color(1f, 1f, 1f, 1f - k);
                r.anchoredPosition = new Vector2(x, home + tall * 0.7f * k);
            });
            praise.gameObject.SetActive(false);
        }

        public void ShowMessage(string which, bool needsTap)
        {
            ShowText(texts.Get(which == "goal" ? goalMetKey : chargedKey), HandlerPose.Puffles, needsTap);
        }

        public void ShowText(string text, HandlerPose pose, bool needsTap)
        {
            talk.Open(pose, text, needsTap);
        }

        public void CloseMessage()
        {
            talk.Close();
        }
    }
}
