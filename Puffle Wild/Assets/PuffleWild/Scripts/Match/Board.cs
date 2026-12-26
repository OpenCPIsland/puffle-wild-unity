using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PuffleWild
{
    public class Board : MonoBehaviour
    {
        const float SwapTime = 0.15f;
        const float FallTime = 0.1f;
        const float SlideTime = 0.15f;
        const float BlastGap = 0.2f;
        const float LeftoverGap = 1.25f;
        const float HintDelay = 5f;

        [SerializeField] GameDatabase database;
        [SerializeField] BoardArt art;
        [SerializeField] Transform berryRoot;
        [SerializeField] Transform effectRoot;

        LevelData level;
        Tile[] tiles = new Tile[0];
        BerryColor[] palette;
        int cascade;
        int working;
        float idleTime;
        Tile swapA;
        Tile swapB;
        bool swapHorizontal;
        Vector2Int[] forced;
        readonly List<Berry> queuedBlasts = new List<Berry>();

        public int Width { get; private set; }
        public int Height { get; private set; }
        public bool Locked { get; set; }
        public bool IsIdle => working == 0 && tiles.Length > 0;
        public bool HasForcedMove => forced != null;
        public Transform EffectRoot => effectRoot;

        public event Action<int, Vector3> Scored;
        public event Action<BerryColor, Vector3> BerryEaten;
        public event Action MoveUsed;
        public event Action Settled;
        public event Action Shuffling;

        public void Build(LevelData data)
        {
            Clear();
            level = data;
            Width = data.width;
            Height = data.height;
            palette = data.colors.Length > 0 ? data.colors : new[] { BerryColor.Red, BerryColor.Blue, BerryColor.Yellow, BerryColor.Green, BerryColor.White };
            tiles = new Tile[Width * Height];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int i = y * Width + x;
                    TileFlags flags = i < data.tiles.Length ? data.tiles[i] : TileFlags.None;
                    tiles[i] = new Tile(x, y, flags, PositionOf(x, y));
                }
            art.Build(tiles, Width, Height);
            for (int i = 0; i < tiles.Length; i++)
            {
                Tile t = tiles[i];
                if (!t.CanHoldBerry) continue;
                BerryColor c = i < data.berries.Length ? data.berries[i] : BerryColor.None;
                if (c == BerryColor.Empty) continue;
                if (c == BerryColor.None || c == BerryColor.Disco) c = SafeColor(t);
                t.Berry = Spawn(c, t.Position);
                BerryPower power = i < data.powers.Length ? data.powers[i] : BerryPower.None;
                if (power != BerryPower.None) MakeSpecial(t, power, c);
                StartCoroutine(t.Berry.Appear(0f));
            }
            StartCoroutine(Begin());
        }

        IEnumerator Begin()
        {
            working++;
            float ready = Time.time + 0.45f;
            yield return Fall();
            if (Time.time < ready) yield return new WaitForSeconds(ready - Time.time);
            yield return Resolve(false);
            working--;
        }

        public void Clear()
        {
            StopAllCoroutines();
            working = 0;
            cascade = 0;
            idleTime = 0f;
            forced = null;
            queuedBlasts.Clear();
            Locked = false;
            tiles = new Tile[0];
            foreach (Transform t in berryRoot) Destroy(t.gameObject);
            foreach (Transform t in effectRoot) Destroy(t.gameObject);
            art.Clear();
        }

        public Vector3 PositionOf(int x, int y)
        {
            return transform.position + new Vector3(x + 0.5f - Width * 0.5f, Height * 0.5f - y - 0.5f, -5.51f);
        }

        public Tile TileAt(int x, int y)
        {
            return x < 0 || y < 0 || x >= Width || y >= Height || tiles.Length == 0 ? null : tiles[y * Width + x];
        }

        public Tile TileUnder(Vector3 world)
        {
            Vector3 p = world - transform.position;
            return TileAt(Mathf.FloorToInt(p.x + Width * 0.5f), Mathf.FloorToInt(Height * 0.5f - p.y));
        }

        public int SnowLeft()
        {
            int n = 0;
            foreach (Tile t in tiles) if (t.HasSnow) n++;
            return n;
        }

        BerryColor RandomColor()
        {
            return palette[UnityEngine.Random.Range(0, palette.Length)];
        }

        BerryColor SafeColor(Tile t)
        {
            for (int tries = 0; tries < 50; tries++)
            {
                BerryColor c = RandomColor();
                if (!SameRun(t, -1, 0, c) && !SameRun(t, 0, -1, c)) return c;
            }
            return RandomColor();
        }

        bool SameRun(Tile t, int dx, int dy, BerryColor c)
        {
            Tile a = TileAt(t.X + dx, t.Y + dy), b = TileAt(t.X + dx * 2, t.Y + dy * 2);
            return a != null && b != null && a.Color == c && b.Color == c;
        }

        Berry Spawn(BerryColor color, Vector3 position)
        {
            BerryData data = database.Berry(color);
            GameObject g = Instantiate(data.prefab, position, Quaternion.identity, berryRoot);
            Berry b = g.GetComponent<Berry>();
            b.Setup(color, BerryPower.None, color);
            return b;
        }

        void Replace(Tile t, BerryColor color, BerryPower power, BerryColor painted)
        {
            if (t.Berry != null) Destroy(t.Berry.gameObject);
            t.Berry = Spawn(color, t.Position);
            t.Berry.Setup(color, power, painted);
            t.Berry.SetPower(power, database.GlowFor(power));
        }

        void MakeSpecial(Tile t, BerryPower power, BerryColor color)
        {
            if (power == BerryPower.ColorBomb)
            {
                Replace(t, BerryColor.Disco, power, color);
                return;
            }
            if (t.Berry == null || t.Berry.Removing || t.Berry.Color != color) Replace(t, color, power, color);
            else t.Berry.SetPower(power, database.GlowFor(power));
        }

        public void ForceMove(Vector2Int from, Vector2Int to)
        {
            forced = new[] { from, to };
            idleTime = HintDelay - 1f;
        }

        public void ClearForcedMove()
        {
            forced = null;
        }

        public bool TrySwipe(Tile a, int dx, int dy)
        {
            if (!IsIdle || Locked || a == null) return false;
            Tile b = TileAt(a.X + dx, a.Y + dy);
            if (!MatchFinder.CanSwap(a, b)) return false;
            if (forced != null)
            {
                Vector2Int p = new Vector2Int(a.X, a.Y), q = new Vector2Int(b.X, b.Y);
                if (!(p == forced[0] && q == forced[1] || p == forced[1] && q == forced[0])) return false;
            }
            StartCoroutine(Swap(a, b, dx != 0));
            return true;
        }

        IEnumerator Swap(Tile a, Tile b, bool horizontal)
        {
            working++;
            idleTime = 0f;
            Sounds.Play(Sound.MoveBerry);
            bool special = MatchFinder.IsSpecialSwap(a, b);
            bool legal = special || MatchFinder.WouldMatch(tiles, Width, Height, a, b);
            yield return Slide(a, b);
            if (!legal)
            {
                Sounds.Play(Sound.NotAMatch);
                yield return Slide(a, b);
                working--;
                yield break;
            }
            forced = null;
            cascade = 0;
            swapA = a;
            swapB = b;
            swapHorizontal = horizontal;
            MoveUsed?.Invoke();
            if (special) yield return SpecialSwap(a, b);
            yield return Resolve(true);
            working--;
        }

        IEnumerator Slide(Tile a, Tile b)
        {
            Berry first = a.Berry, second = b.Berry;
            a.Berry = second;
            b.Berry = first;
            StartCoroutine(Tween.Move(first.transform, b.Position + Vector3.back * 0.3f, SwapTime));
            yield return Tween.Move(second.transform, a.Position, SwapTime);
            yield return null;
            if (first != null) first.transform.position = b.Position;
        }

        IEnumerator SpecialSwap(Tile a, Tile b)
        {
            BerryPower p = a.Berry.Power, q = b.Berry.Power;
            if (p == BerryPower.ColorBomb && q == BerryPower.ColorBomb)
            {
                Sounds.Play(Sound.SuperBlast);
                Quiet(a);
                Quiet(b);
                yield return Blast(b, new List<Tile>(tiles));
                yield break;
            }
            if (p == BerryPower.ColorBomb || q == BerryPower.ColorBomb)
            {
                Tile bomb = p == BerryPower.ColorBomb ? a : b, other = bomb == a ? b : a;
                BerryPower power = other.Berry.Power;
                BerryColor color = other.Berry.Color;
                Sounds.Play(Sound.SuperBlast);
                Quiet(bomb);
                if (power == BerryPower.None)
                {
                    List<Tile> hit = SameColor(color);
                    hit.Add(bomb);
                    yield return Blast(bomb, hit);
                    yield break;
                }
                yield return Blast(bomb, new List<Tile> { bomb });
                List<Tile> all = SameColor(color);
                foreach (Tile t in all)
                {
                    BerryPower made = power == BerryPower.Area ? BerryPower.Area : UnityEngine.Random.value < 0.5f ? BerryPower.Row : BerryPower.Column;
                    if (!t.Berry.HasPower) t.Berry.SetPower(made, database.GlowFor(made));
                }
                yield return new WaitForSeconds(0.3f);
                yield return FireInTurn(all, BlastGap);
                yield break;
            }
            Quiet(a);
            Quiet(b);
            if (p == BerryPower.Area && q == BerryPower.Area)
            {
                Sounds.Play(Sound.ZapBlast);
                yield return Blast(b, Diamond(b, 3));
            }
            else if (p == BerryPower.Area || q == BerryPower.Area)
            {
                Sounds.Play(Sound.ZapBlast);
                yield return Blast(b, WideCross(b));
            }
            else
            {
                Sounds.Play(Sound.LineBlast);
                yield return Blast(b, Cross(b));
            }
        }

        void Quiet(Tile t)
        {
            if (t.Berry != null) t.Berry.SetPower(BerryPower.None, null);
        }

        public IEnumerator FireInTurn(List<Tile> order, float gap)
        {
            foreach (Tile t in order)
            {
                if (t.Berry == null || t.Berry.Removing || !t.Berry.HasPower) continue;
                StartCoroutine(Blast(t, new List<Tile> { t }));
                yield return new WaitForSeconds(gap);
            }
            yield return new WaitForSeconds(0.4f);
        }

        List<Tile> SameColor(BerryColor color)
        {
            List<Tile> list = new List<Tile>();
            foreach (Tile t in tiles) if (t.Berry != null && !t.Berry.Removing && t.Berry.Color == color) list.Add(t);
            return list;
        }

        List<Tile> Cross(Tile c)
        {
            List<Tile> list = new List<Tile>();
            foreach (Tile t in tiles) if (t.X == c.X || t.Y == c.Y) list.Add(t);
            return list;
        }

        List<Tile> WideCross(Tile c)
        {
            List<Tile> list = new List<Tile>();
            foreach (Tile t in tiles) if (Mathf.Abs(t.X - c.X) <= 1 || Mathf.Abs(t.Y - c.Y) <= 1) list.Add(t);
            return list;
        }

        List<Tile> Diamond(Tile c, int radius)
        {
            List<Tile> list = new List<Tile>();
            foreach (Tile t in tiles) if (Mathf.Abs(t.X - c.X) + Mathf.Abs(t.Y - c.Y) <= radius) list.Add(t);
            return list;
        }

        IEnumerator Blast(Tile center, List<Tile> hit)
        {
            HashSet<Tile> all = new HashSet<Tile>();
            Queue<Tile> open = new Queue<Tile>(hit);
            while (open.Count > 0)
            {
                Tile t = open.Dequeue();
                if (t == null || !all.Add(t) || t.Berry == null || t.Berry.Removing || t.HasVine) continue;
                switch (t.Berry.Power)
                {
                    case BerryPower.Row:
                        foreach (Tile o in tiles) if (o.Y == t.Y) open.Enqueue(o);
                        ShowLine(t, true);
                        Sounds.Play(Sound.LineBlast);
                        break;
                    case BerryPower.Column:
                        foreach (Tile o in tiles) if (o.X == t.X) open.Enqueue(o);
                        ShowLine(t, false);
                        Sounds.Play(Sound.LineBlast);
                        break;
                    case BerryPower.Area:
                        foreach (Tile o in Diamond(t, 2)) open.Enqueue(o);
                        Effect(database.zapEffect, t.Position + Vector3.back * 2f);
                        Sounds.Play(Sound.ZapBlast);
                        break;
                    case BerryPower.ColorBomb:
                        foreach (Tile o in SameColor(t.Berry.PaintedColor)) open.Enqueue(o);
                        Sounds.Play(Sound.SuperBlast);
                        break;
                }
            }
            RemoveGroup(all, 1f);
            yield return new WaitForSeconds(0.4f);
        }

        void ShowLine(Tile t, bool row)
        {
            if (database.lineEffect == null) return;
            GameObject g = Effect(database.lineEffect, t.Position + Vector3.back * 2f);
            LineBeam beam = g.GetComponent<LineBeam>();
            if (beam == null) return;
            Vector3 a = row ? PositionOf(0, t.Y) : PositionOf(t.X, 0);
            Vector3 b = row ? PositionOf(Width - 1, t.Y) : PositionOf(t.X, Height - 1);
            beam.Play(t.Position, a, b);
        }

        GameObject Effect(GameObject prefab, Vector3 position)
        {
            return prefab == null ? null : Instantiate(prefab, position, prefab.transform.rotation, effectRoot);
        }

        void RemoveGroup(ICollection<Tile> group, float factor)
        {
            cascade++;
            int points = Mathf.RoundToInt(factor * 50f) * cascade;
            HashSet<Tile> rocks = new HashSet<Tile>();
            bool vine = false, snow = false;
            foreach (Tile t in group)
            {
                if (t.HasVine)
                {
                    vine |= t.BreakVine();
                    continue;
                }
                if (t.HasRock)
                {
                    rocks.Add(t);
                    continue;
                }
                snow |= t.BreakSnow();
                RemoveBerry(t, points);
            }
            foreach (Tile t in group)
            {
                AddRock(rocks, t.X - 1, t.Y);
                AddRock(rocks, t.X + 1, t.Y);
                AddRock(rocks, t.X, t.Y - 1);
                AddRock(rocks, t.X, t.Y + 1);
            }
            foreach (Tile t in rocks) t.BreakRock();
            if (rocks.Count > 0) Sounds.Play(Sound.RockBreak);
            if (vine) Sounds.Play(Sound.VineBreak);
            if (snow) Sounds.Play(Sound.IceBreak);
        }

        void AddRock(HashSet<Tile> rocks, int x, int y)
        {
            Tile t = TileAt(x, y);
            if (t != null && t.HasRock) rocks.Add(t);
        }

        void RemoveBerry(Tile t, int points)
        {
            Berry b = t.Berry;
            if (b == null || b.Removing) return;
            t.Berry = null;
            BerryColor color = b.Color == BerryColor.Disco ? b.PaintedColor : b.Color;
            BerryData data = database.Berry(color);
            if (data != null) Effect(data.splat, t.Position + Vector3.back);
            StartCoroutine(b.Disappear(true));
            Scored?.Invoke(points, t.Position);
            BerryEaten?.Invoke(color, t.Position);
        }

        IEnumerator Resolve(bool fromSwap)
        {
            bool first = fromSwap;
            while (true)
            {
                yield return Fall();
                List<Match> matches = MatchFinder.Find(tiles, Width, Height);
                if (matches.Count == 0) break;
                Sounds.PlayMatch(cascade);
                List<Tile> powered = new List<Tile>();
                List<Action> make = new List<Action>();
                foreach (Match m in matches)
                {
                    foreach (Tile t in m.tiles) if (t.Berry != null && t.Berry.HasPower && !t.HasVine) powered.Add(t);
                    Plan(m, first, make);
                }
                foreach (Match m in matches)
                {
                    List<Tile> plain = new List<Tile>();
                    foreach (Tile t in m.tiles) if (!powered.Contains(t)) plain.Add(t);
                    RemoveGroup(plain, m.ScoreFactor);
                }
                foreach (Tile t in powered) if (t.Berry != null && !t.Berry.Removing) StartCoroutine(Blast(t, new List<Tile> { t }));
                yield return null;
                foreach (Action a in make) a();
                yield return new WaitForSeconds(0.35f);
                first = false;
            }
            swapA = swapB = null;
            if (MatchFinder.PossibleMoves(tiles, Width, Height).Count == 0 && tiles.Length > 0)
            {
                Shuffling?.Invoke();
                yield return ShuffleRings();
                yield return Resolve(false);
                yield break;
            }
            cascade = 0;
            idleTime = 0f;
            Settled?.Invoke();
        }

        void Plan(Match m, bool fromSwap, List<Action> make)
        {
            if (m.shape == MatchShape.Three) return;
            Tile at = null;
            if (m.corner != null) at = m.corner;
            else if (fromSwap)
            {
                if (swapA != null && m.tiles.Contains(swapA)) at = swapA;
                if (swapB != null && m.tiles.Contains(swapB)) at = swapB;
            }
            if (at == null) at = m.tiles[UnityEngine.Random.Range(0, m.tiles.Count)];
            if (at.HasVine) return;
            BerryColor color = at.Color;
            BerryPower power;
            if (m.shape == MatchShape.Five) power = BerryPower.ColorBomb;
            else if (m.shape != MatchShape.Four) power = BerryPower.Area;
            else if (fromSwap) power = swapHorizontal ? BerryPower.Row : BerryPower.Column;
            else power = m.horizontal ? BerryPower.Row : BerryPower.Column;
            Tile target = at;
            make.Add(() =>
            {
                if (target.Berry != null) return;
                Replace(target, power == BerryPower.ColorBomb ? BerryColor.Disco : color, power, color);
                StartCoroutine(target.Berry.Appear(0f));
                Effect(database.madeSpecialEffect, target.Position + Vector3.back);
            });
        }

        class Mover
        {
            public Berry berry;
            public readonly List<Vector3> path = new List<Vector3>();
            public float wait;
        }

        IEnumerator Fall()
        {
            Dictionary<Berry, Mover> movers = new Dictionary<Berry, Mover>();
            bool moved = true;
            int step = 0;
            while (moved)
            {
                moved = false;
                for (int y = Height - 1; y >= 0; y--)
                    for (int x = 0; x < Width; x++)
                    {
                        Tile t = tiles[y * Width + x];
                        if (!t.CanHoldBerry || t.Berry != null) continue;
                        if (FallInto(t, t, new List<Vector3> { t.Position }, movers, step)) moved = true;
                    }
                step++;
                if (step > 64) break;
            }
            if (movers.Count == 0) yield break;
            int left = movers.Count;
            foreach (Mover m in movers.Values) StartCoroutine(Travel(m, () => left--));
            while (left > 0) yield return null;
            Sounds.Play(Sound.BerryFall);
        }

        Tile Above(Tile t)
        {
            Tile a = TileAt(t.X, t.Y - 1);
            while (a != null && a.IsHole) a = TileAt(a.X, a.Y - 1);
            return a;
        }

        Tile Beside(Tile t, int side)
        {
            Tile a = TileAt(t.X + side, t.Y - 1);
            return a == null || a.HasRock || a.HasVine || a.IsVoid && !a.IsHole ? null : a;
        }

        bool CanFill(Tile t)
        {
            Tile a = Above(t);
            if (a == null) return true;
            if (!a.IsLocked && (a.Berry != null || CanFill(a))) return true;
            for (int side = -1; side <= 1; side += 2)
            {
                Tile b = Beside(t, side);
                if (b != null && (b.Berry != null || CanFill(b))) return true;
            }
            return false;
        }

        bool FallInto(Tile goal, Tile at, List<Vector3> path, Dictionary<Berry, Mover> movers, int step)
        {
            Tile a = Above(at);
            if (a == null)
            {
                Berry fresh = Spawn(RandomColor(), PositionOf(at.X, -1));
                Mover m = new Mover { berry = fresh, wait = step * FallTime };
                m.path.AddRange(path);
                movers[fresh] = m;
                goal.Berry = fresh;
                return true;
            }
            if (!a.IsLocked)
            {
                if (a.Berry != null)
                {
                    Take(a, goal, path, movers, step);
                    return true;
                }
                if (CanFill(a)) return false;
            }
            int first = UnityEngine.Random.value < 0.5f ? -1 : 1;
            for (int side = first; side == first || side == -first; side -= first * 2)
            {
                Tile b = Beside(at, side);
                if (b == null) continue;
                if (b.Berry != null)
                {
                    Take(b, goal, path, movers, step);
                    return true;
                }
                if (!CanFill(b)) continue;
                if (!b.IsHole) return false;
                List<Vector3> longer = new List<Vector3> { b.Position };
                longer.AddRange(path);
                return FallInto(goal, b, longer, movers, step);
            }
            return false;
        }

        void Take(Tile from, Tile to, List<Vector3> path, Dictionary<Berry, Mover> movers, int step)
        {
            Berry b = from.Berry;
            from.Berry = null;
            to.Berry = b;
            if (!movers.TryGetValue(b, out Mover m))
            {
                m = new Mover { berry = b, wait = step * FallTime };
                movers[b] = m;
            }
            m.path.AddRange(path);
        }

        IEnumerator Travel(Mover m, Action done)
        {
            Transform t = m.berry.transform;
            if (m.wait > 0f)
            {
                t.localScale = t.position.y > PositionOf(0, 0).y + 0.5f ? Vector3.zero : t.localScale;
                yield return new WaitForSeconds(m.wait);
            }
            t.localScale = Vector3.one;
            foreach (Vector3 p in m.path)
            {
                if (t == null) break;
                float distance = Mathf.Max(Mathf.Abs(p.x - t.position.x), Mathf.Abs(p.y - t.position.y));
                float per = Mathf.Abs(p.x - t.position.x) > 0.01f && Mathf.Abs(p.y - t.position.y) < 0.01f ? SlideTime : FallTime;
                yield return Tween.Move(t, p, distance * per);
            }
            if (m.berry != null) m.berry.Land();
            done();
        }

        public IEnumerator ShuffleRings()
        {
            working++;
            List<Tile> open = new List<Tile>();
            foreach (Tile t in tiles) if (!t.IsLocked && t.Berry != null && !t.Berry.HasPower) open.Add(t);
            Vector2 center = new Vector2((Width - 1) * 0.5f, (Height - 1) * 0.5f);
            Func<Tile, float> ring = t => Mathf.Max(Mathf.Abs(t.X - center.x), Mathf.Abs(t.Y - center.y)) * 0.1f;
            Sounds.Play(Sound.ShuffleOut);
            foreach (Tile t in open) StartCoroutine(HideAfter(t.Berry, ring(t)));
            yield return new WaitForSeconds(Mathf.Max(Width, Height) * 0.05f + 0.55f);
            Rearrange(open);
            Sounds.Play(Sound.ShuffleIn);
            foreach (Tile t in open) StartCoroutine(t.Berry.Appear(ring(t)));
            yield return new WaitForSeconds(Mathf.Max(Width, Height) * 0.05f + 0.55f);
            working--;
        }

        IEnumerator HideAfter(Berry b, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (b != null) yield return b.Disappear(false);
        }

        void Rearrange(List<Tile> open)
        {
            BerryColor[] colors = new BerryColor[open.Count];
            for (int i = 0; i < colors.Length; i++) colors[i] = open[i].Berry.Color;
            for (int tries = 0; tries < 200; tries++)
            {
                List<BerryColor> bag = new List<BerryColor>(colors);
                if (tries >= 100)
                    for (int i = 0; i < bag.Count; i++) if (Array.IndexOf(palette, bag[i]) >= 0) bag[i] = RandomColor();
                foreach (Tile t in open)
                {
                    if (t.Berry != null) Destroy(t.Berry.gameObject);
                    t.Berry = null;
                }
                foreach (Tile t in open)
                {
                    int pick = UnityEngine.Random.Range(0, bag.Count);
                    for (int k = 0; k < bag.Count && (SameRun(t, -1, 0, bag[pick]) || SameRun(t, 0, -1, bag[pick])); k++) pick = (pick + 1) % bag.Count;
                    t.Berry = Spawn(bag[pick], t.Position);
                    t.Berry.transform.localScale = Vector3.zero;
                    bag.RemoveAt(pick);
                }
                if (MatchFinder.PossibleMoves(tiles, Width, Height).Count > 0) return;
            }
        }

        public IEnumerator Sweep(Func<float> x, float end)
        {
            working++;
            List<Tile> open = new List<Tile>();
            foreach (Tile t in tiles) if (!t.IsLocked && t.Berry != null && !t.Berry.HasPower) open.Add(t);
            HashSet<Tile> gone = new HashSet<Tile>();
            Sounds.Play(Sound.ShuffleOut);
            float time = 0f;
            while (gone.Count < open.Count && time < 6f)
            {
                float now = x();
                foreach (Tile t in open)
                    if (t.Position.x <= now && gone.Add(t)) StartCoroutine(t.Berry.Disappear(false));
                if (now >= end) break;
                time += Time.deltaTime;
                yield return null;
            }
            foreach (Tile t in open) if (gone.Add(t)) StartCoroutine(t.Berry.Disappear(false));
            yield return new WaitForSeconds(0.45f);
            Rearrange(open);
            Sounds.Play(Sound.ShuffleIn);
            foreach (Tile t in open) StartCoroutine(t.Berry.Appear(t.X * 0.1f));
            yield return new WaitForSeconds(Width * 0.1f + 0.45f);
            yield return Resolve(false);
            working--;
        }

        public Tile RandomPlainTile()
        {
            List<Tile> list = new List<Tile>();
            foreach (Tile t in tiles) if (!t.IsLocked && t.Berry != null && !t.Berry.HasPower && !t.Berry.Removing) list.Add(t);
            return list.Count == 0 ? null : list[UnityEngine.Random.Range(0, list.Count)];
        }

        Tile RandomTarget(int left, int top, int right, int bottom)
        {
            List<Tile> list = new List<Tile>();
            foreach (Tile t in tiles)
                if (t.X >= left && t.X <= right && t.Y >= top && t.Y <= bottom && !t.IsLocked && t.Berry != null) list.Add(t);
            return list.Count == 0 ? RandomPlainTile() : list[UnityEngine.Random.Range(0, list.Count)];
        }

        public Tile RowTarget()
        {
            return RandomTarget(0, 1, Width - 1, Height - 1);
        }

        public Tile InnerTarget()
        {
            return RandomTarget(1, 1, Width - 2, Height - 2);
        }

        public void SparkleAround(Tile center)
        {
            foreach (Tile t in tiles)
                if (Mathf.Abs(t.X - center.X) <= 1 && Mathf.Abs(t.Y - center.Y) <= 1 && !t.IsLocked && t.Berry != null)
                    Effect(database.madeSpecialEffect, t.Position + Vector3.back);
        }

        public void MakeRandomSpecial(Tile t)
        {
            if (t == null || t.Berry == null) return;
            BerryPower p = UnityEngine.Random.value < 0.5f ? BerryPower.Area : UnityEngine.Random.value < 0.5f ? BerryPower.Row : BerryPower.Column;
            MakeSpecial(t, p, t.Berry.Color);
            t.Berry.Hop();
            Effect(database.madeSpecialEffect, t.Position + Vector3.back);
        }

        public IEnumerator PowerRow(int row)
        {
            working++;
            List<Tile> hit = new List<Tile>();
            foreach (Tile t in tiles) if (t.Y == row) hit.Add(t);
            Sounds.Play(Sound.LineBlast);
            yield return Blast(TileAt(0, row), hit);
            yield return Resolve(false);
            working--;
        }

        public IEnumerator PowerCross(Tile center)
        {
            working++;
            Sounds.Play(Sound.ZapBlast);
            yield return Blast(center, WideCross(center));
            yield return Resolve(false);
            working--;
        }

        public IEnumerator PowerDone()
        {
            working++;
            yield return Resolve(false);
            working--;
        }

        public void BeginPower()
        {
            working++;
        }

        public void EndPower()
        {
            working--;
        }

        public bool HasLeftovers => NextLeftover() != null;

        Tile NextLeftover()
        {
            foreach (Tile t in tiles)
                if (t.Berry != null && !t.Berry.Removing && t.Berry.HasPower && !t.HasVine) return t;
            return null;
        }

        public IEnumerator FireLeftovers()
        {
            working++;
            for (Tile next = NextLeftover(); next != null; next = NextLeftover())
            {
                float fired = Time.time;
                yield return Blast(next, new List<Tile> { next });
                yield return Resolve(false);
                if (HasLeftovers) yield return new WaitForSeconds(Mathf.Max(0f, fired + LeftoverGap - Time.time));
            }
            working--;
        }

        void Update()
        {
            if (!IsIdle || Locked || Time.timeScale == 0f) return;
            idleTime += Time.deltaTime;
            if (idleTime < HintDelay) return;
            idleTime = forced != null ? HintDelay - 1f : 0f;
            ShowHint();
        }

        void ShowHint()
        {
            Vector2Int[] move = forced;
            if (move == null)
            {
                List<Vector2Int[]> moves = MatchFinder.PossibleMoves(tiles, Width, Height);
                if (moves.Count == 0) return;
                move = moves[UnityEngine.Random.Range(0, moves.Count)];
                Sounds.Play(Sound.Hint);
            }
            Tile a = TileAt(move[0].x, move[0].y), b = TileAt(move[1].x, move[1].y);
            Sparkle(a);
            Sparkle(b);
        }

        void Sparkle(Tile t)
        {
            if (t == null || t.Berry == null) return;
            t.Berry.Hop();
            Effect(database.hintEffect, t.Position + Vector3.back);
        }
    }
}
