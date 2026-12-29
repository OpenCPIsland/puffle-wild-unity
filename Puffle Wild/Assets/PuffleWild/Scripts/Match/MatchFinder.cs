using System.Collections.Generic;
using UnityEngine;

namespace PuffleWild
{
    public enum MatchShape
    {
        Three, Four, T, L, Five
    }

    public class Match
    {
        public MatchShape shape;
        public readonly List<Tile> tiles = new List<Tile>();
        public Tile corner;
        public bool horizontal;

        public float ScoreFactor
        {
            get
            {
                switch (shape)
                {
                    case MatchShape.Three: return 1f;
                    case MatchShape.Four: return 1.5f;
                    default: return 2f;
                }
            }
        }
    }

    public static class MatchFinder
    {
        class Line
        {
            public bool horizontal;
            public readonly List<Tile> tiles = new List<Tile>();
        }

        public static List<Match> Find(Tile[] tiles, int width, int height)
        {
            List<Line> lines = new List<Line>();
            for (int y = 0; y < height; y++) Collect(tiles, width, height, 0, y, 1, 0, lines);
            for (int x = 0; x < width; x++) Collect(tiles, width, height, x, 0, 0, 1, lines);

            List<Match> found = new List<Match>();
            HashSet<Tile> used = new HashSet<Tile>();
            foreach (Line line in lines)
                if (line.tiles.Count >= 5) Add(found, used, MatchShape.Five, line, null);
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (Line a in lines)
                {
                    if (!a.horizontal || Touches(used, a)) continue;
                    foreach (Line b in lines)
                    {
                        if (b.horizontal || Touches(used, b)) continue;
                        Tile corner = a.tiles.Find(t => b.tiles.Contains(t));
                        if (corner == null) continue;
                        bool isL = AtEnd(a, corner) && AtEnd(b, corner);
                        if (isL != (pass == 0)) continue;
                        Match m = Add(found, used, isL ? MatchShape.L : MatchShape.T, a, b);
                        m.corner = corner;
                        break;
                    }
                }
            }
            foreach (Line line in lines)
                if (line.tiles.Count == 4 && !Touches(used, line)) Add(found, used, MatchShape.Four, line, null);
            foreach (Line line in lines)
                if (line.tiles.Count == 3 && !Touches(used, line)) Add(found, used, MatchShape.Three, line, null);
            return found;
        }

        static bool Touches(HashSet<Tile> used, Line line)
        {
            foreach (Tile t in line.tiles) if (used.Contains(t)) return true;
            return false;
        }

        static bool AtEnd(Line line, Tile t)
        {
            return line.tiles[0] == t || line.tiles[line.tiles.Count - 1] == t;
        }

        static Match Add(List<Match> found, HashSet<Tile> used, MatchShape shape, Line a, Line b)
        {
            Match m = new Match { shape = shape, horizontal = a.horizontal };
            foreach (Tile t in a.tiles) if (used.Add(t)) m.tiles.Add(t);
            if (b != null) foreach (Tile t in b.tiles) if (used.Add(t)) m.tiles.Add(t);
            found.Add(m);
            return m;
        }

        static void Collect(Tile[] tiles, int width, int height, int x, int y, int dx, int dy, List<Line> lines)
        {
            Line line = null;
            BerryColor color = BerryColor.None;
            while (x < width && y < height)
            {
                Tile t = tiles[y * width + x];
                if (line != null && t.Color == color && color != BerryColor.None) line.tiles.Add(t);
                else
                {
                    if (line != null && line.tiles.Count >= 3) lines.Add(line);
                    color = t.Color;
                    line = null;
                    if (color != BerryColor.None)
                    {
                        line = new Line { horizontal = dx == 1 };
                        line.tiles.Add(t);
                    }
                }
                x += dx;
                y += dy;
            }
            if (line != null && line.tiles.Count >= 3) lines.Add(line);
        }

        public static bool CanSwap(Tile a, Tile b)
        {
            return a != null && b != null && !a.IsLocked && !b.IsLocked
                && a.Berry != null && b.Berry != null && !a.Berry.Removing && !b.Berry.Removing;
        }

        public static bool IsSpecialSwap(Tile a, Tile b)
        {
            if (a.Berry.Power == BerryPower.ColorBomb || b.Berry.Power == BerryPower.ColorBomb) return true;
            return a.Berry.HasPower && b.Berry.HasPower;
        }

        public static bool WouldMatch(Tile[] tiles, int width, int height, Tile a, Tile b)
        {
            Berry keep = a.Berry;
            a.Berry = b.Berry;
            b.Berry = keep;
            bool result = InLine(tiles, width, height, a) || InLine(tiles, width, height, b);
            keep = a.Berry;
            a.Berry = b.Berry;
            b.Berry = keep;
            return result;
        }

        static bool InLine(Tile[] tiles, int width, int height, Tile t)
        {
            BerryColor c = t.Color;
            if (c == BerryColor.None) return false;
            int across = 1 + Count(tiles, width, height, t, 1, 0, c) + Count(tiles, width, height, t, -1, 0, c);
            int down = 1 + Count(tiles, width, height, t, 0, 1, c) + Count(tiles, width, height, t, 0, -1, c);
            return across >= 3 || down >= 3;
        }

        static int Count(Tile[] tiles, int width, int height, Tile t, int dx, int dy, BerryColor c)
        {
            int n = 0, x = t.X + dx, y = t.Y + dy;
            while (x >= 0 && y >= 0 && x < width && y < height && tiles[y * width + x].Color == c)
            {
                n++;
                x += dx;
                y += dy;
            }
            return n;
        }

        public static List<Tile> MatchedBy(Tile[] tiles, int width, int height, Tile a, Tile b, bool all)
        {
            if (IsSpecialSwap(a, b)) return new List<Tile> { a, b };
            Berry keep = a.Berry;
            a.Berry = b.Berry;
            b.Berry = keep;
            List<Tile> found = RunsThrough(tiles, width, height, a, all);
            Tile from = b;
            if (found.Count == 0)
            {
                found = RunsThrough(tiles, width, height, b, all);
                from = a;
            }
            b.Berry = a.Berry;
            a.Berry = keep;
            if (found.Count > 0) found[0] = from;
            return found;
        }

        static List<Tile> RunsThrough(Tile[] tiles, int width, int height, Tile t, bool all)
        {
            List<Tile> found = new List<Tile>();
            BerryColor c = t.Color;
            if (c == BerryColor.None) return found;
            for (int down = 0; down < 2; down++)
            {
                int dx = 1 - down, dy = down;
                int before = Count(tiles, width, height, t, -dx, -dy, c), after = Count(tiles, width, height, t, dx, dy, c);
                if (before + after < 2 || found.Count > 0 && !all) continue;
                if (!all)
                {
                    before = Mathf.Min(before, 2);
                    after = 2 - before;
                }
                if (found.Count == 0) found.Add(t);
                for (int i = -before; i <= after; i++)
                    if (i != 0) found.Add(tiles[(t.Y + dy * i) * width + t.X + dx * i]);
            }
            return found;
        }

        public static List<Vector2Int[]> PossibleMoves(Tile[] tiles, int width, int height)
        {
            List<Vector2Int[]> moves = new List<Vector2Int[]>();
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    Tile a = tiles[y * width + x];
                    if (x + 1 < width) Check(tiles, width, height, a, tiles[y * width + x + 1], moves);
                    if (y + 1 < height) Check(tiles, width, height, a, tiles[(y + 1) * width + x], moves);
                }
            return moves;
        }

        static void Check(Tile[] tiles, int width, int height, Tile a, Tile b, List<Vector2Int[]> moves)
        {
            if (!CanSwap(a, b)) return;
            if (IsSpecialSwap(a, b) || WouldMatch(tiles, width, height, a, b))
                moves.Add(new[] { new Vector2Int(a.X, a.Y), new Vector2Int(b.X, b.Y) });
        }
    }
}
