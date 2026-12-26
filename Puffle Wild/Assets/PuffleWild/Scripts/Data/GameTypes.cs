using System;

namespace PuffleWild
{
    public enum BerryColor
    {
        None, Red, Blue, Black, White, Yellow, Green, Purple, Brown, Pink, Orange, Rainbow, Gold, Disco, Empty
    }

    public enum BerryPower
    {
        None, Row, Column, ColorBomb, Area
    }

    [Flags]
    public enum TileFlags
    {
        None = 0,
        Blocked = 1,
        Hole = 2,
        Ice = 4,
        ThickIce = 8,
        RockLow = 16,
        RockMid = 32,
        RockFull = 64,
        Vine = 128
    }

    public enum PufflePower
    {
        ChangeOneBerry, BlastRow, ShuffleBoard, BlastCross, ChangeThreeBerries, ExtraMoves, ManyExtraMoves
    }

    public enum LoseReason
    {
        Score, Berries, Snow
    }
}
