using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PuffleWild
{
    public class LevelStartScreen : GameScreen
    {
        [Serializable]
        class SlotView
        {
            public Button button;
            public Image portrait;
            public GameObject plus;
            public GameObject glow;
        }

        [Serializable]
        class BerryView
        {
            public GameObject root;
            public Image icon;
        }

        [Serializable]
        class GoalView
        {
            public GameObject root;
            public Image icon;
            public TMP_Text amount;
        }

        const float GoalMiddle = -9.6f;
        const float GoalGap = 190f;
        const float PortraitScale = 1.126f;
        const float PulseDelay = 0.67f;
        const float PulseGap = 0.5f;
        const float PulseTime = 0.3f;
        const float PulseSize = 1.25f;
        const float GlowTime = 0.4f;
        const float GlowSmall = 0.75f;
        const float GlowBig = 1.5f;

        [SerializeField] GameDatabase database;
        [SerializeField] TMP_Text header;
        [SerializeField] TMP_Text goalText;
        [SerializeField] GoalView[] goals;
        [SerializeField] GameObject berryRow;
        [SerializeField] BerryView[] berries;
        [SerializeField] Sprite scoreIcon;
        [SerializeField] Sprite snowIcon;
        [SerializeField] SlotView[] slots;
        [SerializeField] GameObject slotArea;
        [SerializeField] Button playButton;
        [SerializeField] string scoreKey;
        [SerializeField] string berriesKey;
        [SerializeField] string snowKey;
        [SerializeField] string levelKey;

        LevelData level;

        protected override void Awake()
        {
            base.Awake();
            playButton.onClick.AddListener(() => flow.StartLevel(level));
            for (int i = 0; i < slots.Length; i++)
            {
                int slot = i;
                slots[i].button.onClick.AddListener(() => flow.OpenPuffleSelect(slot));
            }
        }

        public void Open(LevelData data)
        {
            level = data;
            MapData map = Array.Find(database.maps, m => m.zone == data.zone);
            header.text = texts.Get(map.nameKey).Trim() + "  " + (data.bonus ? "Bonus " : "") + texts.Get(levelKey).Trim() + " " + data.number;
            ShowGoals(data);
            ShowBerries(data);
            ShowSlots();
        }

        void ShowGoals(LevelData data)
        {
            bool pop = data.berryGoals.Length > 0;
            string text = pop ? texts.Get(berriesKey) : data.clearSnow ? texts.Get(snowKey) : texts.Get(scoreKey).Replace("000", data.scoreGoal.ToString("N0"));
            goalText.text = text.Trim();
            int shown = pop ? Mathf.Min(goals.Length, data.berryGoals.Length) : 1;
            for (int i = 0; i < goals.Length; i++)
            {
                goals[i].root.SetActive(i < shown);
                if (i >= shown) continue;
                RectTransform place = (RectTransform)goals[i].root.transform;
                place.anchoredPosition = new Vector2(GoalMiddle + (i - (shown - 1) * 0.5f) * GoalGap, place.anchoredPosition.y);
                goals[i].icon.sprite = pop ? database.Berry(data.berryGoals[i].color).icon : data.clearSnow ? snowIcon : scoreIcon;
                goals[i].amount.text = (pop ? data.berryGoals[i].amount : data.clearSnow ? CountSnow(data) : data.scoreGoal).ToString("N0");
            }
        }

        static int CountSnow(LevelData data)
        {
            int n = 0;
            foreach (TileFlags t in data.tiles) if ((t & (TileFlags.Ice | TileFlags.ThickIce)) != 0) n++;
            return n;
        }

        void ShowBerries(LevelData data)
        {
            berryRow.SetActive(data.colors.Length > 0);
            for (int i = 0; i < berries.Length; i++)
            {
                bool on = i < data.colors.Length;
                berries[i].root.SetActive(on);
                if (on) berries[i].icon.sprite = database.Berry(data.colors[i]).icon;
            }
        }

        void ShowSlots()
        {
            int[] chosen = flow.ChosenPuffles;
            for (int i = 0; i < slots.Length; i++)
            {
                PuffleData p = i < chosen.Length ? database.Puffle(chosen[i]) : null;
                slots[i].portrait.gameObject.SetActive(p != null);
                slots[i].plus.SetActive(p == null);
                slots[i].plus.transform.localScale = Vector3.one;
                slots[i].glow.SetActive(false);
                if (p == null) continue;
                slots[i].portrait.sprite = p.selectedIcon;
                slots[i].portrait.rectTransform.sizeDelta = p.selectedIcon.rect.size * PortraitScale;
            }
        }

        public override void Show()
        {
            base.Show();
            Sounds.Play(Sound.WindowOpen);
            if (level != null) Open(level);
            float wait = PulseDelay;
            foreach (SlotView s in slots)
            {
                if (!s.plus.activeSelf) continue;
                StartCoroutine(PulsePlus(s.plus.transform, wait));
                StartCoroutine(PulseGlow(s.glow, wait));
                wait += PulseGap;
            }
        }

        IEnumerator PulsePlus(Transform plus, float wait)
        {
            yield return new WaitForSeconds(wait);
            yield return Tween.Run(PulseTime, k => plus.localScale = Vector3.one * Mathf.Lerp(1f, PulseSize, Tween.EaseInOut(k)));
            Sounds.Play(Sound.PuffleSlot);
            yield return Tween.Run(PulseTime, k => plus.localScale = Vector3.one * Mathf.Lerp(PulseSize, 1f, Tween.EaseInOut(k)));
        }

        IEnumerator PulseGlow(GameObject glow, float wait)
        {
            yield return new WaitForSeconds(wait);
            glow.SetActive(true);
            yield return Tween.Run(GlowTime, k => glow.transform.localScale = Vector3.one * Mathf.Lerp(GlowSmall, GlowBig, Tween.EaseInOut(k)));
            yield return Tween.Run(GlowTime, k => glow.transform.localScale = Vector3.one * Mathf.Lerp(GlowBig, GlowSmall, Tween.EaseInOut(k)));
            glow.SetActive(false);
        }

        public override void Back()
        {
            flow.CloseLevelStart();
        }
    }
}
