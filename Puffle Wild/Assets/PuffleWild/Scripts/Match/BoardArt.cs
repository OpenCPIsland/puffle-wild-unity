using System.Collections.Generic;
using UnityEngine;

namespace PuffleWild
{
    public class BoardArt : MonoBehaviour
    {
        const float BorderThickness = 0.2124f;

        [SerializeField] Sprite tileSprite;
        [SerializeField] Sprite straight;
        [SerializeField] Sprite outerCorner;
        [SerializeField] Sprite innerCorner;
        [SerializeField] BlockerView rock;
        [SerializeField] BlockerView snow;
        [SerializeField] BlockerView vine;

        readonly List<GameObject> made = new List<GameObject>();
        Tile[] tiles;
        int width;
        int height;

        public void Clear()
        {
            foreach (GameObject g in made) if (g != null) Destroy(g);
            made.Clear();
        }

        bool Open(int x, int y)
        {
            return x >= 0 && y >= 0 && x < width && y < height && !tiles[y * width + x].IsVoid;
        }

        public void Build(Tile[] board, int w, int h)
        {
            Clear();
            tiles = board;
            width = w;
            height = h;
            foreach (Tile t in tiles)
            {
                Vector3 p = t.Position;
                if (Open(t.X, t.Y))
                {
                    Piece(tileSprite, new Vector3(p.x, p.y, -1f), 0f, 1f / tileSprite.bounds.size.x, 0);
                    Edges(t, p);
                }
                else InnerCorners(t, p);
                if (t.HasRock) t.BlockView = Blocker(rock, t, -7.01f);
                if (t.HasVine) t.BlockView = Blocker(vine, t, -7.01f);
                if (t.HasSnow) t.SnowView = Blocker(snow, t, -4.01f);
            }
        }

        BlockerView Blocker(BlockerView prefab, Tile t, float z)
        {
            BlockerView b = Instantiate(prefab, new Vector3(t.Position.x, t.Position.y, z), prefab.transform.rotation, transform);
            made.Add(b.gameObject);
            b.Begin(t);
            return b;
        }

        void Edges(Tile t, Vector3 p)
        {
            bool up = Open(t.X, t.Y - 1), down = Open(t.X, t.Y + 1), left = Open(t.X - 1, t.Y), right = Open(t.X + 1, t.Y);
            float off = 0.5f + BorderThickness * 0.5f;
            if (!up) Straight(t, p + Vector3.up * off, 0f, left, right, Open(t.X - 1, t.Y - 1), Open(t.X + 1, t.Y - 1));
            if (!down) Straight(t, p + Vector3.down * off, 180f, right, left, Open(t.X + 1, t.Y + 1), Open(t.X - 1, t.Y + 1));
            if (!left) Straight(t, p + Vector3.left * off, 90f, down, up, Open(t.X - 1, t.Y + 1), Open(t.X - 1, t.Y - 1));
            if (!right) Straight(t, p + Vector3.right * off, 270f, up, down, Open(t.X + 1, t.Y - 1), Open(t.X + 1, t.Y + 1));
            if (!up && !left) Corner(p, -1f, 1f, 0f);
            if (!up && !right) Corner(p, 1f, 1f, 270f);
            if (!down && !left) Corner(p, -1f, -1f, 90f);
            if (!down && !right) Corner(p, 1f, -1f, 180f);
        }

        void Straight(Tile t, Vector3 p, float angle, bool before, bool after, bool cutBefore, bool cutAfter)
        {
            float start = !before ? 0.55f : cutBefore ? BorderThickness : 0f;
            float end = !after ? 0.55f : cutAfter ? BorderThickness : 0f;
            float length = 1f - start - end;
            if (length < 0.05f) return;
            Vector3 along = Quaternion.Euler(0f, 0f, angle) * Vector3.right;
            p += along * (start - end) * 0.5f;
            GameObject g = Piece(straight, new Vector3(p.x, p.y, -3f), angle, 1f, 1);
            g.transform.localScale = new Vector3(length / straight.bounds.size.x, BorderThickness / straight.bounds.size.y, 1f);
        }

        void Corner(Vector3 p, float x, float y, float angle)
        {
            const float shift = 0.23f;
            Piece(outerCorner, new Vector3(p.x + x * shift, p.y + y * shift, -3.01f), angle, 1f, 2);
        }

        void InnerCorners(Tile t, Vector3 p)
        {
            bool up = Open(t.X, t.Y - 1), down = Open(t.X, t.Y + 1), left = Open(t.X - 1, t.Y), right = Open(t.X + 1, t.Y);
            float x = 0.5f - innerCorner.bounds.size.x * 0.5f, y = 0.5f - innerCorner.bounds.size.y * 0.5f;
            if (up && left) Piece(innerCorner, new Vector3(p.x - x, p.y + y, -3.02f), 0f, 1f, 3);
            if (down && left) Piece(innerCorner, new Vector3(p.x - x, p.y - y, -3.02f), 90f, 1f, 3);
            if (up && right) Piece(innerCorner, new Vector3(p.x + x, p.y + y, -3.02f), 270f, 1f, 3);
            if (down && right) Piece(innerCorner, new Vector3(p.x + x, p.y - y, -3.02f), 180f, 1f, 3);
        }

        GameObject Piece(Sprite sprite, Vector3 position, float angle, float scale, int order)
        {
            GameObject g = new GameObject(sprite.name);
            g.transform.SetParent(transform, false);
            g.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
            g.transform.localScale = Vector3.one * scale;
            SpriteRenderer r = g.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingOrder = order;
            made.Add(g);
            return g;
        }
    }
}
