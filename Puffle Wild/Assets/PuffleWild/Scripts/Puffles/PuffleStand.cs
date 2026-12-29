using System;
using System.Collections;
using UnityEngine;

namespace PuffleWild
{
    public class PuffleStand : MonoBehaviour
    {
        [Serializable]
        class Slot
        {
            public Transform feet;
            public Transform fill;
            public SpriteRenderer fillColor;
            public GameObject bar;
            [NonSerialized] public Puffle puffle;
            [NonSerialized] public bool hidden;
            [NonSerialized] public bool full;
            [NonSerialized] public GameObject sparkle;
        }

        const float FlightTime = 0.8f;

        [SerializeField] GameDatabase database;
        [SerializeField] Slot[] slots = new Slot[3];
        [SerializeField] float puffleScale = 5f;
        [SerializeField] Transform effectRoot;

        public event Action Ate;

        public int Count => slots.Length;

        public Puffle PuffleAt(int slot)
        {
            return slots[slot].puffle;
        }

        public void SetPuffle(int slot, int id)
        {
            Slot s = slots[slot];
            if (s.puffle != null) Destroy(s.puffle.gameObject);
            s.puffle = null;
            PuffleData data = database.Puffle(id);
            if (data != null)
            {
                GameObject g = Instantiate(data.prefab, s.feet.position + new Vector3(0f, 0f, -10f - slot * 4f), Quaternion.identity, s.feet);
                g.transform.localScale = Vector3.one * (puffleScale / s.feet.lossyScale.x);
                s.puffle = g.GetComponent<Puffle>();
                s.puffle.Fed += () => ShowCharge(s);
                s.puffle.BecameCharged += p => s.full = true;
                BerryData berry = database.Berry(data.eats);
                s.fillColor.color = berry.barColor;
            }
            ShowCharge(s);
            Hide(slot, s.hidden);
        }

        public void Hide(int slot, bool hidden)
        {
            Slot s = slots[slot];
            s.hidden = hidden;
            if (s.puffle != null) s.puffle.gameObject.SetActive(!hidden);
        }

        public bool IsHidden(int slot)
        {
            return slots[slot].hidden || slots[slot].puffle == null;
        }

        void ShowCharge(Slot s)
        {
            float k = s.puffle == null ? 0f : s.puffle.Charge;
            if (k < 1f) s.full = false;
            s.fill.localScale = new Vector3(k, 1f, 1f);
            Ate?.Invoke();
        }

        void Update()
        {
            foreach (Slot s in slots)
            {
                bool on = s.full && s.puffle != null && !s.hidden && !s.puffle.Busy;
                if (on == (s.sparkle != null)) continue;
                if (on) Sparkle(s);
                else Destroy(s.sparkle);
            }
        }

        void Sparkle(Slot s)
        {
            if (database.chargeSparkle == null) return;
            s.sparkle = Instantiate(database.chargeSparkle, s.bar.transform.position + Vector3.back * 9f, Quaternion.identity, effectRoot);
            ClipPlayer player = s.sparkle.GetComponent<ClipPlayer>();
            player.Play(player.Current, true);
        }

        public void ShowPowerText(int slot)
        {
            Slot s = slots[slot];
            if (database.powerText == null || s.puffle.Data.powerText == null) return;
            Vector3 p = s.bar.GetComponentInChildren<Renderer>().bounds.center;
            p.z = -24f;
            Instantiate(database.powerText, p, Quaternion.identity, effectRoot).Show(s.puffle.Data.powerText);
            if (database.hintEffect != null) Instantiate(database.hintEffect, p + Vector3.forward, database.hintEffect.transform.rotation, effectRoot);
        }

        public void Feed(BerryColor color, Vector3 from)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                Slot s = slots[i];
                if (IsHidden(i) || s.puffle.Data.eats != color || !s.puffle.WantsMore || s.puffle.Busy) continue;
                s.puffle.ExpectBerry();
                StartCoroutine(Fly(s.puffle, color, from));
                return;
            }
        }

        IEnumerator Fly(Puffle puffle, BerryColor color, Vector3 from)
        {
            GameObject prefab = database.Berry(color).globule;
            Sounds.Play(Sound.FeedPuffle);
            Vector3 feet = puffle.transform.position;
            Vector3 top = feet + new Vector3(0.5f, 4f, 0f), to = feet + new Vector3(0.2f, 1f, 0f);
            top.z = to.z = from.z = -18f;
            GameObject g = Instantiate(prefab, from, Quaternion.identity, effectRoot);
            g.transform.localScale = Vector3.one * 1.5f;
            yield return Tween.Run(FlightTime, k =>
            {
                if (g == null) return;
                Vector3 a = Vector3.Lerp(from, top, k), b = Vector3.Lerp(top, to, k);
                Vector3 way = b - a;
                g.transform.SetPositionAndRotation(Vector3.Lerp(a, b, k), Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg + 180f));
            });
            Destroy(g);
            if (puffle != null) puffle.ReceiveBerry();
        }

        public int SlotUnder(Vector3 world)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (IsHidden(i)) continue;
                Vector3 d = world - slots[i].feet.position;
                if (Mathf.Abs(d.x) < 0.95f && d.y > -0.35f && d.y < 1.6f) return i;
            }
            return -1;
        }

        public void Celebrate(bool won)
        {
            foreach (Slot s in slots)
            {
                if (s.puffle == null || !s.puffle.isActiveAndEnabled) continue;
                if (won) s.puffle.Celebrate();
                else s.puffle.Sulk();
            }
        }

        public void Clear()
        {
            StopAllCoroutines();
            foreach (Slot s in slots)
            {
                if (s.puffle != null) Destroy(s.puffle.gameObject);
                s.puffle = null;
                s.hidden = false;
                s.full = false;
                s.fill.localScale = new Vector3(0f, 1f, 1f);
            }
            foreach (Transform t in effectRoot) Destroy(t.gameObject);
        }
    }
}
