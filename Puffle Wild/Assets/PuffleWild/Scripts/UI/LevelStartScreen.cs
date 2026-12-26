using System;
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
        }

        [Serializable]
        class GoalView
        {
            public GameObject root;
            public Image icon;
            public TMP_Text amount;
        }

        [SerializeField] GameDatabase database;
        [SerializeField] TMP_Text header;
        [SerializeField] TMP_Text goalText;
        [SerializeField] GoalView[] goals;
        [SerializeField] SlotView[] slots;
        [SerializeField] GameObject slotArea;
        [SerializeField] Button playButton;
        [SerializeField] string scoreKey;
        [SerializeField] string berriesKey;
        [SerializeField] string snowKey;
        [SerializeField] string movesKey;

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
            header.text = texts.Get(map.nameKey).Trim() + "  " + (data.bonus ? "Bonus " : "") + data.number;
            bool berries = data.berryGoals.Length > 0;
            string text = berries ? texts.Get(berriesKey) : data.clearSnow ? texts.Get(snowKey) : texts.Get(scoreKey).Replace("000", data.scoreGoal.ToString("N0"));
            string limit = data.HasTimer ? data.seconds / 60 + ":" + (data.seconds % 60).ToString("00") : data.moves.ToString();
            goalText.text = text + (berries ? "" : "\n<size=80%>" + limit + "</size>");
            for (int i = 0; i < goals.Length; i++)
            {
                bool on = berries && i < data.berryGoals.Length;
                goals[i].root.SetActive(on);
                if (!on) continue;
                goals[i].icon.sprite = database.Berry(data.berryGoals[i].color).icon;
                goals[i].amount.text = data.berryGoals[i].amount.ToString();
            }
            ShowSlots();
        }

        void ShowSlots()
        {
            int[] chosen = flow.ChosenPuffles;
            for (int i = 0; i < slots.Length; i++)
            {
                PuffleData p = i < chosen.Length ? database.Puffle(chosen[i]) : null;
                slots[i].portrait.gameObject.SetActive(p != null);
                slots[i].plus.SetActive(p == null);
                if (p != null) slots[i].portrait.sprite = p.portrait;
            }
        }

        public override void Show()
        {
            base.Show();
            Sounds.Play(Sound.WindowOpen);
            if (level != null) Open(level);
        }

        public override void Back()
        {
            flow.CloseLevelStart();
        }
    }
}
