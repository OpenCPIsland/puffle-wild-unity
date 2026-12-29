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
        const float LimitIconSize = 1.6f;
        const float LimitGlow = 4f;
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
        [SerializeField] RectTransform limitGlow;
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
        Coroutine praising;

        public bool MessageShown => talk.IsOpen;
        public bool MessageBlocks => talk.IsOpen && talk.WaitsForTap;

        public void Setup(LevelData data)
        {
            level = data;
            praise.gameObject.SetActive(false);
            talk.Clear();
            goalGlow.gameObject.SetActive(false);
            limitGlow.gameObject.SetActive(false);
            goalText.rectTransform.localScale = limitText.rectTransform.localScale = limitIcon.rectTransform.localScale = Vector3.one;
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
            PlaceStars();
            ShowStars(0);
            ShowScore(0);
        }

        public void ShowScore(int score)
        {
            scoreText.text = score.ToString("N0");
            ratingFill.fillAmount = Mathf.Clamp01(score / (float)Mathf.Max(1, level.star3));
        }

        void PlaceStars()
        {
            RectTransform bar = ratingFill.rectTransform;
            float left = bar.anchoredPosition.x - bar.sizeDelta.x * 0.5f;
            int[] scores = { level.star1, level.star2, level.star3 };
            for (int i = 0; i < starImages.Length; i++)
                starImages[i].rectTransform.anchoredPosition = new Vector2(left + bar.sizeDelta.x * scores[i] / Mathf.Max(1, level.star3), bar.anchoredPosition.y);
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

        public IEnumerator ShowBrief()
        {
            limitGlow.gameObject.SetActive(true);
            yield return Highlight(limitIcon.rectTransform, limitGlow, LimitIconSize, LimitGlow);
            Sounds.Play(Sound.GoalShown);
            yield return Highlight(limitText.rectTransform, limitGlow, GoalSize, LimitGlow);
            limitGlow.gameObject.SetActive(false);
            goalGlow.gameObject.SetActive(true);
            if (goalText.gameObject.activeSelf) yield return HighlightGoal(goalText.rectTransform, ScoreGlow);
            foreach (GoalItem g in goalItems)
                if (g.root.activeSelf) yield return HighlightGoal((RectTransform)g.root.transform, g.color == BerryColor.None ? SnowGlow : BerryGlow);
            goalGlow.gameObject.SetActive(false);
        }

        IEnumerator HighlightGoal(RectTransform goal, float glowSize)
        {
            Sounds.Play(Sound.GoalShown);
            return Highlight(goal, goalGlow, GoalSize, glowSize);
        }

        static IEnumerator Highlight(RectTransform item, RectTransform glow, float size, float glowSize)
        {
            glow.anchoredPosition = item.anchoredPosition;
            yield return Tween.Run(GrowTime, k => Enlarge(item, glow, size, glowSize, Tween.EaseOut(k)));
            yield return Tween.Run(ShrinkTime, k => Enlarge(item, glow, size, glowSize, 1f - Tween.EaseOut(k)));
        }

        static void Enlarge(RectTransform item, RectTransform glow, float size, float glowSize, float amount)
        {
            item.localScale = Vector3.one * Mathf.Lerp(1f, size, amount);
            glow.localScale = Vector3.one * glowSize * amount;
        }

        public void FloatPoints(int points, Vector3 where)
        {
            StartCoroutine(Rise(points.ToString(), where, 24f));
        }

        public void FloatBonus(string text)
        {
            StartCoroutine(Rise(text, limitText.transform.position, 60f));
        }

        IEnumerator Rise(string text, Vector3 where, float size)
        {
            TMP_Text t = Instantiate(floatPrefab, floatRoot);
            t.text = text;
            t.fontSize = size;
            RectTransform r = t.rectTransform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(floatRoot, view.WorldToScreenPoint(where), null, out Vector2 p);
            r.anchoredPosition = p;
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
            if (which == "goal") talk.Open(HandlerPose.Goal, texts.Get(goalMetKey), needsTap, off => SaveData.GoalMessageOff = off);
            else ShowText(texts.Get(chargedKey), HandlerPose.Puffles, needsTap);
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
