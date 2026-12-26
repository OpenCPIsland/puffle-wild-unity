using System.Collections;
using UnityEngine;

namespace PuffleWild
{
    public class Tile
    {
        const TileFlags Rock = TileFlags.RockLow | TileFlags.RockMid | TileFlags.RockFull;
        const TileFlags Snow = TileFlags.Ice | TileFlags.ThickIce;

        public readonly int X;
        public readonly int Y;
        public readonly Vector3 Position;

        public TileFlags Flags;
        public Berry Berry;
        public BlockerView SnowView;
        public BlockerView BlockView;

        public Tile(int x, int y, TileFlags flags, Vector3 position)
        {
            X = x;
            Y = y;
            Flags = flags;
            Position = position;
        }

        public bool IsVoid => (Flags & (TileFlags.Blocked | TileFlags.Hole)) != 0;
        public bool IsHole => (Flags & TileFlags.Hole) != 0;
        public bool HasRock => (Flags & Rock) != 0;
        public bool HasVine => (Flags & TileFlags.Vine) != 0;
        public bool HasSnow => (Flags & Snow) != 0;
        public bool CanHoldBerry => !IsVoid && !HasRock;
        public bool IsLocked => IsVoid || HasRock || HasVine;
        public bool CanMatch => CanHoldBerry && Berry != null && !Berry.Removing && Berry.Color != BerryColor.Disco;
        public BerryColor Color => CanMatch ? Berry.Color : BerryColor.None;

        public bool BreakRock()
        {
            if (!HasRock) return false;
            TileFlags old = Flags & Rock;
            Flags &= ~Rock;
            if ((old & TileFlags.RockFull) != 0) Flags |= TileFlags.RockMid;
            else if ((old & TileFlags.RockMid) != 0) Flags |= TileFlags.RockLow;
            if (BlockView != null) BlockView.Show(this);
            return true;
        }

        public bool BreakVine()
        {
            if (!HasVine) return false;
            Flags &= ~TileFlags.Vine;
            if (BlockView != null) BlockView.Show(this);
            return true;
        }

        public bool BreakSnow()
        {
            if (!HasSnow) return false;
            bool thick = (Flags & TileFlags.ThickIce) != 0;
            Flags &= ~Snow;
            if (thick) Flags |= TileFlags.Ice;
            if (SnowView != null) SnowView.Show(this);
            return true;
        }
    }
}
