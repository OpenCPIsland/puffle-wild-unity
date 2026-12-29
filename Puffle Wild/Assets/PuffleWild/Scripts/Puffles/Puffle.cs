using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PuffleWild
{
    [RequireComponent(typeof(ClipPlayer))]
    public class Puffle : MonoBehaviour
    {
        enum State
        {
            Idle, ToEat, Eating, FromEat, ToCharged, Charged, Power, Finished, Tapped
        }

        [SerializeField] PuffleData data;
        [SerializeField] ClipPlayer player;
        [SerializeField] GameObject model;

        Renderer[] skin;
        Material plainMaterial;
        readonly List<GameObject> props = new List<GameObject>();
        readonly List<KeyValuePair<GameObject, float>> lateProps = new List<KeyValuePair<GameObject, float>>();
        State state;
        PuffleSequence sequence;
        int segment;
        Vector3 propShift;
        float gunAngle;
        bool waiting;

        public PuffleData Data => data;
        public int Eaten { get; private set; }
        public int OnTheWay { get; private set; }
        public bool IsCharged => Eaten >= data.berriesToCharge;
        public bool WantsMore => Eaten < data.berriesToCharge;
        public float Charge => Mathf.Clamp01((float)Eaten / data.berriesToCharge);
        public bool Busy => state == State.Power;
        public bool Ready => IsCharged && (state == State.Charged || state == State.ToCharged);

        public event Action Fed;
        public event Action<Puffle> BecameCharged;

        void OnEnable()
        {
            player.Finished += SegmentFinished;
            if (sequence == null) Idle();
        }

        void OnDisable()
        {
            player.Finished -= SegmentFinished;
            ClearProps();
            sequence = null;
        }

        void Idle()
        {
            if (OnTheWay > 0)
            {
                GoEat();
                return;
            }
            if (IsCharged)
            {
                GetCharged();
                return;
            }
            state = State.Idle;
            float roll = UnityEngine.Random.value;
            PuffleSequence next = roll < 0.85f ? data.idle : roll < 0.95f ? data.blink : data.lookAround;
            Run(next.IsEmpty ? data.idle : next);
        }

        void Run(PuffleSequence next)
        {
            sequence = next;
            segment = 0;
            waiting = false;
            ShowSegment();
        }

        void ShowSegment()
        {
            ClearProps();
            model.SetActive(true);
            if (sequence == null || sequence.IsEmpty)
            {
                Advance();
                return;
            }
            PuffleSegment s = sequence.segments[segment];
            player.Play(s.clip, s.loop && (state == State.Charged || state == State.Finished));
            foreach (PuffleProp p in s.props)
            {
                if (p.prefab == null) continue;
                GameObject g = Instantiate(p.prefab, transform);
                g.transform.localPosition = Vector3.zero;
                g.transform.position += propShift;
                g.transform.localRotation = Quaternion.identity;
                g.transform.localScale = Vector3.one;
                props.Add(g);
                if (p.clip != null) g.GetComponent<ClipPlayer>().Play(p.clip, s.loop);
                if (p.visibleFrom > 0f)
                {
                    foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) r.forceRenderingOff = true;
                    lateProps.Add(new KeyValuePair<GameObject, float>(g, p.visibleFrom));
                }
            }
        }

        void ClearProps()
        {
            foreach (GameObject g in props) if (g != null) Destroy(g);
            props.Clear();
            lateProps.Clear();
        }

        void Update()
        {
            if (sequence == null || sequence.IsEmpty) return;
            float time = player.Time;
            float hide = sequence.segments[Mathf.Min(segment, sequence.segments.Length - 1)].hideAt;
            if (hide >= 0f && time >= hide && model.activeSelf) model.SetActive(false);
            for (int i = lateProps.Count - 1; i >= 0; i--)
            {
                if (time < lateProps[i].Value) continue;
                if (lateProps[i].Key != null)
                    foreach (Renderer r in lateProps[i].Key.GetComponentsInChildren<Renderer>()) r.forceRenderingOff = false;
                lateProps.RemoveAt(i);
            }
        }

        void SegmentFinished(AnimationClip clip)
        {
            if (sequence != null && segment + 1 < sequence.segments.Length)
            {
                segment++;
                ShowSegment();
                return;
            }
            Advance();
        }

        void Advance()
        {
            switch (state)
            {
                case State.Idle:
                case State.Tapped:
                    Idle();
                    break;
                case State.ToEat:
                    state = State.Eating;
                    if (OnTheWay > 0) Run(data.eat);
                    else StopEating();
                    break;
                case State.Eating:
                    Run(data.eat);
                    break;
                case State.FromEat:
                    if (IsCharged) GetCharged();
                    else Idle();
                    break;
                case State.ToCharged:
                    state = State.Charged;
                    if (data.chargedLoop != null) Sounds.Loop(data.chargedLoop);
                    Run(data.charged);
                    break;
                case State.Charged:
                    Run(data.charged);
                    break;
                case State.Power:
                    waiting = true;
                    break;
            }
        }

        public void Tap()
        {
            if (state != State.Idle && state != State.Tapped || data.tap.IsEmpty) return;
            state = State.Tapped;
            if (data.tapSounds.Length > 0) Sounds.Play(data.tapSounds[UnityEngine.Random.Range(0, data.tapSounds.Length)]);
            Sounds.Play(Sound.PuffleHop);
            Run(data.tap);
        }

        public void Snuggle()
        {
            state = State.Tapped;
            Run(data.snuggle);
        }

        void GoEat()
        {
            state = State.ToEat;
            Run(data.idleToEat);
        }

        void StopEating()
        {
            state = State.FromEat;
            Run(data.eatToIdle);
        }

        void Wear(bool charged)
        {
            if (data.chargedMaterial == null) return;
            if (skin == null)
            {
                skin = model.GetComponentsInChildren<Renderer>(true);
                plainMaterial = skin[0].sharedMaterial;
            }
            foreach (Renderer r in skin) r.sharedMaterial = charged ? data.chargedMaterial : plainMaterial;
        }

        void GetCharged()
        {
            Wear(true);
            state = State.ToCharged;
            Sounds.Play(data.chargedSound);
            Run(data.idleToCharged);
            BecameCharged?.Invoke(this);
        }

        public void ExpectBerry()
        {
            OnTheWay++;
            Eaten++;
            if (state == State.Idle) GoEat();
        }

        public void ReceiveBerry()
        {
            OnTheWay = Mathf.Max(0, OnTheWay - 1);
            Sounds.Play(Sound.PuffleEat);
            Fed?.Invoke();
            if (state == State.Eating && OnTheWay == 0) StopEating();
        }

        public void SetCharge(float amount)
        {
            Eaten = Mathf.FloorToInt(data.berriesToCharge * amount);
            Fed?.Invoke();
            if (IsCharged && state == State.Idle) GetCharged();
        }

        public void Celebrate()
        {
            StartCoroutine(FinishAfter(data.win, Sound.PuffleCelebrate));
        }

        public void Sulk()
        {
            StartCoroutine(FinishAfter(data.lose, Sound.PuffleNotReady));
        }

        IEnumerator FinishAfter(PuffleSequence next, Sound sound)
        {
            yield return new WaitForSeconds(UnityEngine.Random.value);
            state = State.Finished;
            if (sound == Sound.PuffleCelebrate) Sounds.Play(sound);
            Run(next);
        }

        public IEnumerator PlayPower(PuffleSequence next)
        {
            state = State.Power;
            if (next.IsEmpty) yield break;
            Run(next);
            while (!waiting) yield return null;
        }

        public IEnumerator PlayPower(PuffleSequence next, float leadIn)
        {
            state = State.Power;
            if (next.IsEmpty) yield break;
            Run(next);
            while (!waiting && player.Time < leadIn) yield return null;
        }

        public IEnumerator WaitForSequence()
        {
            while (state == State.Power && !waiting) yield return null;
        }

        public void MoveProps(Vector3 shift)
        {
            foreach (GameObject g in props) if (g != null) g.transform.position += shift - propShift;
            propShift = shift;
        }

        public void AimGun(float angle)
        {
            gunAngle = angle;
        }

        void LateUpdate()
        {
            if (gunAngle == 0f || string.IsNullOrEmpty(data.gunHead)) return;
            Transform head = FindBone(data.gunHead);
            if (head != null) head.rotation = Quaternion.AngleAxis(gunAngle, Vector3.forward) * head.rotation;
        }

        public Transform FindBone(string bone)
        {
            foreach (GameObject g in props)
                foreach (Transform t in g.GetComponentsInChildren<Transform>()) if (t.name == bone) return t;
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true)) if (t.name == bone) return t;
            return null;
        }

        public void StartPower()
        {
            Sounds.Loop(null);
            state = State.Power;
            Sounds.Play(data.powerSound);
        }

        public void EndPower()
        {
            Eaten = 0;
            propShift = Vector3.zero;
            gunAngle = 0f;
            ClearProps();
            model.SetActive(true);
            Wear(false);
            Fed?.Invoke();
            Idle();
        }
    }
}
