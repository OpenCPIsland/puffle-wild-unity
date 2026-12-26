using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PuffleWild
{
    public class PuffleSelectScreen : GameScreen
    {
        [SerializeField] GameDatabase database;
        [SerializeField] PuffleCard cardPrefab;
        [SerializeField] RectTransform cardRoot;
        [SerializeField] ScrollRect scroll;
        [SerializeField] Image bigPortrait;
        [SerializeField] Button[] slotButtons;
        [SerializeField] Image[] slotPortraits;
        [SerializeField] GameObject[] slotMarks;
        [SerializeField] Button playButton;
        [SerializeField] Image dragged;

        readonly List<PuffleCard> cards = new List<PuffleCard>();
        int slot;
        PuffleData picked;

        protected override void Awake()
        {
            base.Awake();
            playButton.onClick.AddListener(flow.StartChosenLevel);
            for (int i = 0; i < slotButtons.Length; i++)
            {
                int n = i;
                slotButtons[i].onClick.AddListener(() => SelectSlot(n));
            }
        }

        public void Open(int first)
        {
            if (cards.Count == 0) Build();
            SelectSlot(first);
        }

        void Build()
        {
            foreach (PuffleData p in database.puffles)
            {
                PuffleCard c = Instantiate(cardPrefab, cardRoot);
                c.Setup(p, this);
                cards.Add(c);
            }
        }

        void SelectSlot(int n)
        {
            slot = n;
            int id = flow.ChosenPuffles[n];
            PuffleData p = database.Puffle(id);
            Describe(p != null ? p : database.puffles[0]);
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < slotPortraits.Length; i++)
            {
                PuffleData p = database.Puffle(flow.ChosenPuffles[i]);
                slotPortraits[i].gameObject.SetActive(p != null);
                if (p != null) slotPortraits[i].sprite = p.portrait;
                slotMarks[i].SetActive(i == slot);
            }
            foreach (PuffleCard c in cards) c.Show(texts, SaveData.HasPuffle(database, c.Data.id), Array.IndexOf(flow.ChosenPuffles, c.Data.id) >= 0);
        }

        void Describe(PuffleData p)
        {
            picked = p;
            bigPortrait.sprite = p.portrait;
        }

        public void Tap(PuffleData p)
        {
            Describe(p);
            if (!SaveData.HasPuffle(database, p.id))
            {
                Sounds.Play(Sound.LevelLocked);
                return;
            }
            Put(p, slot);
            slot = (slot + 1) % slotButtons.Length;
            Refresh();
        }

        void Put(PuffleData p, int where)
        {
            for (int i = 0; i < slotButtons.Length; i++) if (i != where && flow.ChosenPuffles[i] == p.id) flow.Choose(i, -1);
            flow.Choose(where, p.id);
            Sounds.Play(Sound.DropPuffle);
        }

        public void BeginDrag(PuffleData p)
        {
            Describe(p);
            dragged.sprite = p.portrait;
            dragged.gameObject.SetActive(true);
            Sounds.Play(Sound.PickPuffle);
        }

        public void Drag(PointerEventData e)
        {
            dragged.transform.position = e.position;
        }

        public void EndDrag(PointerEventData e)
        {
            dragged.gameObject.SetActive(false);
            for (int i = 0; i < slotButtons.Length; i++)
            {
                if (!RectTransformUtility.RectangleContainsScreenPoint((RectTransform)slotButtons[i].transform, e.position)) continue;
                Put(picked, i);
                slot = i;
                Refresh();
                return;
            }
        }

        public override void Back()
        {
            flow.ClosePuffleSelect();
        }
    }
}
