using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PuffleWild
{
    public class PufflePowers : MonoBehaviour
    {
        const int ManyExtraPoints = 2000;
        const float GunTurnSpeed = 344f;
        const float PropTravelTime = 0.133f;

        [SerializeField] Board board;
        [SerializeField] GameDatabase database;
        [SerializeField] Camera view;

        public event Action<int, int> Bonus;
        public event Action<int, Vector3> BonusPoints;

        public IEnumerator Use(Puffle puffle, bool timed)
        {
            PuffleData d = puffle.Data;
            board.BeginPower();
            puffle.StartPower();
            switch (d.power)
            {
                case PufflePower.ChangeOneBerry: yield return Throw(puffle); break;
                case PufflePower.BlastRow:
                    if (d.powerAction.IsEmpty) yield return LaserRow(puffle);
                    else yield return FireRow(puffle);
                    break;
                case PufflePower.ShuffleBoard: yield return Shuffle(puffle); break;
                case PufflePower.BlastCross:
                    if (d.powerAction.IsEmpty) yield return SnowCross(puffle);
                    else yield return LaserCross(puffle);
                    break;
                case PufflePower.ChangeThreeBerries:
                    if (d.powerAction.IsEmpty) yield return ThreeFromPerch(puffle);
                    else yield return ThreeFromProp(puffle);
                    break;
                default: yield return Extra(puffle, timed); break;
            }
            puffle.EndPower();
            board.EndPower();
            yield return board.PowerDone();
        }

        IEnumerator Throw(Puffle puffle)
        {
            yield return puffle.PlayPower(puffle.Data.powerStart);
            Tile target = board.RandomPlainTile();
            PuffleSequence s = puffle.Data.powerAction;
            if (s.IsEmpty)
            {
                board.MakeRandomSpecial(target);
                yield break;
            }
            StartCoroutine(puffle.PlayPower(s));
            if (target != null)
            {
                Vector3 way = target.Position - puffle.transform.position;
                way.z = 0f;
                puffle.MoveProps(way);
            }
            yield return puffle.WaitForSequence();
            board.MakeRandomSpecial(target);
        }

        IEnumerator FireRow(Puffle puffle)
        {
            PuffleData d = puffle.Data;
            yield return puffle.PlayPower(d.powerStart);
            Tile target = board.RowTarget();
            Vector3 home = puffle.transform.position;
            StandAt(puffle, target, home);
            StartCoroutine(puffle.PlayPower(d.powerAction));
            yield return new WaitForSeconds(0.75f);
            if (target != null) yield return board.PowerRow(target.Y);
            yield return puffle.WaitForSequence();
            puffle.transform.position = home;
            yield return puffle.PlayPower(d.powerEnd);
        }

        void StandAt(Puffle puffle, Tile target, Vector3 home)
        {
            if (target != null) puffle.transform.position = new Vector3(target.Position.x, target.Position.y - 0.5f, home.z - 8f);
        }

        IEnumerator LaserRow(Puffle puffle)
        {
            Tile target = board.RowTarget();
            Transform muzzle = puffle.FindBone(puffle.Data.gunMuzzle);
            if (target == null || muzzle == null)
            {
                yield return puffle.PlayPower(puffle.Data.powerStart);
                yield break;
            }
            Vector2 way = target.Position - muzzle.position;
            float angle = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
            for (float now = 0f; !Mathf.Approximately(now, angle);)
            {
                now = Mathf.MoveTowards(now, angle, GunTurnSpeed * Time.deltaTime);
                puffle.AimGun(now);
                yield return null;
            }
            float began = Time.time;
            StartCoroutine(puffle.PlayPower(puffle.Data.powerStart));
            muzzle = puffle.FindBone(puffle.Data.gunMuzzle);
            yield return null;
            Vector3 tip = muzzle != null ? muzzle.position : puffle.transform.position;
            tip.z = target.Position.z - 3f;
            Show(database.muzzleEffect, tip);
            yield return Until(began + 0.83f);
            if (muzzle != null) tip = new Vector3(muzzle.position.x, muzzle.position.y, tip.z);
            GameObject beam = Show(database.lineEffect, tip);
            if (beam != null && beam.TryGetComponent(out LineBeam line)) line.Shoot(tip, new Vector3(target.Position.x, target.Position.y, tip.z));
            yield return Until(began + 1.1f);
            Show(database.impactEffect, target.Position + Vector3.back * 3f);
            yield return Until(began + 2f);
            yield return board.PowerRow(target.Y);
            yield return puffle.WaitForSequence();
        }

        GameObject Show(GameObject prefab, Vector3 position)
        {
            return prefab == null ? null : Instantiate(prefab, position, prefab.transform.rotation, board.EffectRoot);
        }

        static IEnumerator Until(float time)
        {
            while (Time.time < time) yield return null;
        }

        IEnumerator Shuffle(Puffle puffle)
        {
            StartCoroutine(puffle.PlayPower(puffle.Data.powerStart));
            yield return null;
            Transform bone = puffle.FindBone(puffle.Data.sweepBone);
            float x = float.MinValue;
            float end = board.PositionOf(board.Width - 1, 0).x + 1f;
            yield return board.Sweep(() => x = bone != null ? Mathf.Max(x, bone.position.x) : end, end);
            yield return puffle.WaitForSequence();
        }

        IEnumerator LaserCross(Puffle puffle)
        {
            PuffleData d = puffle.Data;
            yield return puffle.PlayPower(d.powerStart);
            Tile target = board.InnerTarget();
            Vector3 home = puffle.transform.position;
            StandAt(puffle, target, home);
            float began = Time.time;
            StartCoroutine(puffle.PlayPower(d.powerAction));
            yield return Until(began + 0.8f);
            if (target != null) Show(database.crossEffect, target.Position + Vector3.back * 3f);
            yield return Until(began + 1.85f);
            if (target != null) yield return board.PowerCross(target);
            yield return puffle.WaitForSequence();
            puffle.transform.position = home;
            yield return puffle.PlayPower(d.powerEnd);
        }

        IEnumerator SnowCross(Puffle puffle)
        {
            float began = Time.time;
            StartCoroutine(puffle.PlayPower(puffle.Data.powerStart));
            yield return Until(began + 2f);
            Tile target = board.InnerTarget();
            if (target != null) board.SparkleAround(target);
            yield return Until(began + 2.8f);
            if (target != null) yield return board.PowerCross(target);
            yield return puffle.WaitForSequence();
        }

        IEnumerator ThreeFromPerch(Puffle puffle)
        {
            float began = Time.time;
            StartCoroutine(puffle.PlayPower(puffle.Data.powerStart));
            List<Tile> changed = new List<Tile>();
            yield return ChangeOneByOne(puffle, changed, began + 1f);
            yield return board.FireInTurn(changed, 0.2f);
            yield return puffle.WaitForSequence();
        }

        IEnumerator ThreeFromProp(Puffle puffle)
        {
            PuffleData d = puffle.Data;
            yield return puffle.PlayPower(d.powerStart);
            Vector3 home = puffle.transform.position;
            Vector3 middle = board.transform.position;
            Vector3 way = new Vector3(middle.x - home.x, middle.y - home.y, -8f);
            StartCoroutine(puffle.PlayPower(d.powerAction));
            for (float k = 0f; k < 1f;)
            {
                k = Mathf.Min(1f, k + Time.deltaTime / PropTravelTime);
                puffle.MoveProps(way * k);
                yield return null;
            }
            yield return puffle.WaitForSequence();
            float began = Time.time;
            StartCoroutine(puffle.PlayPower(d.powerEnd));
            List<Tile> changed = new List<Tile>();
            if (d.gridEffect != null)
            {
                yield return ChangeOneByOne(puffle, changed, began + 1f);
                yield return board.FireInTurn(changed, 0.2f);
                yield return puffle.WaitForSequence();
            }
            else
            {
                yield return Until(began + 1f);
                while (changed.Count < 3 && ChangeAnother(changed)) { }
                yield return puffle.WaitForSequence();
                yield return board.FireInTurn(changed, 0.25f);
            }
            puffle.MoveProps(Vector3.zero);
        }

        bool ChangeAnother(List<Tile> changed)
        {
            Tile t = board.RandomPlainTile();
            if (t == null) return false;
            changed.Add(t);
            board.MakeRandomSpecial(t);
            return true;
        }

        IEnumerator ChangeOneByOne(Puffle puffle, List<Tile> changed, float start)
        {
            float shown = 0f;
            for (int i = 0; i < 3; i++)
            {
                yield return Until(start + i * 0.2f);
                if (!ChangeAnother(changed)) break;
                GameObject g = Show(puffle.Data.gridEffect, changed[changed.Count - 1].Position + Vector3.back * 3f);
                if (g != null && g.TryGetComponent(out ClipPlayer p) && p.Current != null) shown = Time.time + p.Current.length;
            }
            yield return Until(shown);
        }

        IEnumerator Extra(Puffle puffle, bool timed)
        {
            PuffleData d = puffle.Data;
            bool many = d.power == PufflePower.ManyExtraMoves;
            float began = Time.time;
            yield return puffle.PlayPower(d.powerStart);
            Vector3 home = puffle.transform.position;
            Vector3 corner = view.transform.position + new Vector3(-view.orthographicSize * view.aspect, view.orthographicSize, 0f);
            puffle.transform.position = new Vector3(corner.x + d.counterSpot.x, corner.y + d.counterSpot.y, home.z - 8f);
            StartCoroutine(puffle.PlayPower(d.powerAction));
            yield return Until(began + (many ? 2.5f : 3.5f));
            Bonus?.Invoke(timed ? 0 : many ? 10 : 5, timed ? many ? 20 : 10 : 0);
            if (many) BonusPoints?.Invoke(ManyExtraPoints, home);
            yield return puffle.WaitForSequence();
            puffle.transform.position = home;
            yield return puffle.PlayPower(d.powerEnd);
        }
    }
}
