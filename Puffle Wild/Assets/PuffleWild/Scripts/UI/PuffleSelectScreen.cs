using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PuffleWild
{
    public class PuffleSelectScreen : GameScreen
    {
        const float DropWidth = 160f;
        const float DropHeight = 95f;

        [SerializeField] GameDatabase database;
        [SerializeField] PuffleCard cardPrefab;
        [SerializeField] RectTransform cardRoot;
        [SerializeField] PuffleStage stage;
        [SerializeField] PufflePerch[] perches;
        [SerializeField] Button playButton;
        [SerializeField] RectTransform dragged;

        readonly List<PuffleCard> cards = new List<PuffleCard>();
        Image draggedImage;
        PuffleData held;
        int heldFrom = -1;
        int firstSlot;

        protected override void Awake()
        {
            base.Awake();
            draggedImage = dragged.GetComponent<Image>();
            playButton.onClick.AddListener(flow.StartChosenLevel);
            for (int i = 0; i < perches.Length; i++) perches[i].Setup(this, i);
        }

        public void Open(int slot)
        {
            firstSlot = slot;
            if (cards.Count == 0) Build();
            foreach (PuffleCard c in cards) c.gameObject.SetActive(SaveData.HasPuffle(database, c.Data.id));
            stage.Open();
            Refresh(true);
        }

        public override void Hide()
        {
            LetGo();
            stage.Close();
            base.Hide();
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

        void Refresh(bool instant)
        {
            for (int i = 0; i < perches.Length; i++)
            {
                PuffleData p = held != null && heldFrom == i ? null : database.Puffle(flow.ChosenPuffles[i]);
                stage.Put(i, p);
                perches[i].Show(p == null);
            }
            foreach (PuffleCard c in cards) if (c.gameObject.activeSelf) c.Show(texts, c.Data != held && PerchOf(c.Data) < 0, instant);
        }

        int PerchOf(PuffleData p)
        {
            return Array.IndexOf(flow.ChosenPuffles, p.id);
        }

        void LetGo()
        {
            held = null;
            heldFrom = -1;
            dragged.gameObject.SetActive(false);
        }

        public bool Lift(PuffleData p, PointerEventData e)
        {
            return Hold(p, -1, e);
        }

        public bool LiftFrom(int slot, PointerEventData e)
        {
            return Hold(database.Puffle(flow.ChosenPuffles[slot]), slot, e);
        }

        bool Hold(PuffleData p, int from, PointerEventData e)
        {
            if (held != null || p == null) return false;
            held = p;
            heldFrom = from;
            draggedImage.sprite = p.portrait;
            dragged.sizeDelta = p.portrait.rect.size;
            dragged.gameObject.SetActive(true);
            Drag(e);
            Sounds.Play(Sound.PickPuffle);
            Refresh(false);
            return true;
        }

        public void Drag(PointerEventData e)
        {
            if (held != null) dragged.position = e.position;
        }

        public void Drop(PointerEventData e)
        {
            if (held == null) return;
            PuffleData p = held;
            int from = heldFrom, to = PerchUnder(e.position);
            LetGo();
            if (to >= 0)
            {
                if (from >= 0) flow.Choose(from, flow.ChosenPuffles[to]);
                flow.Choose(to, p.id);
                Sounds.Play(Sound.DropPuffle);
            }
            else if (from >= 0) flow.Choose(from, -1);
            Refresh(false);
        }

        int PerchUnder(Vector2 point)
        {
            int best = -1;
            float nearest = float.MaxValue;
            for (int i = 0; i < perches.Length; i++)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)perches[i].transform, point, null, out Vector2 away);
                if (Mathf.Abs(away.x) > DropWidth || Mathf.Abs(away.y) > DropHeight || away.sqrMagnitude >= nearest) continue;
                nearest = away.sqrMagnitude;
                best = i;
            }
            return best;
        }

        public void Send(PuffleData p)
        {
            if (held != null) return;
            int at = PerchOf(p);
            if (at >= 0)
            {
                TakeOff(at);
                return;
            }
            int to = flow.ChosenPuffles[firstSlot] < 0 ? firstSlot : Array.IndexOf(flow.ChosenPuffles, -1);
            flow.Choose(to < 0 ? firstSlot : to, p.id);
            Sounds.Play(Sound.DropPuffle);
            Refresh(false);
        }

        public void TakeOff(int slot)
        {
            if (held != null || flow.ChosenPuffles[slot] < 0) return;
            flow.Choose(slot, -1);
            Sounds.Play(Sound.PickPuffle);
            Refresh(false);
        }

        public void Tickle(int slot)
        {
            stage.Tap(slot);
        }

        public override void Back()
        {
            flow.ClosePuffleSelect();
        }
    }
}
