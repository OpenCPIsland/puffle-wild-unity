using UnityEngine;

namespace PuffleWild
{
    public class BlockerView : MonoBehaviour
    {
        [SerializeField] ClipPlayer player;
        [SerializeField] AnimationClip rockFullBreak;
        [SerializeField] AnimationClip rockMidBreak;
        [SerializeField] AnimationClip rockLowBreak;
        [SerializeField] AnimationClip snowThickBreak;
        [SerializeField] AnimationClip snowBreak;
        [SerializeField] AnimationClip vineBreak;

        TileFlags shown;

        const TileFlags Watched = TileFlags.RockFull | TileFlags.RockMid | TileFlags.RockLow | TileFlags.Ice | TileFlags.ThickIce | TileFlags.Vine;

        TileFlags Mine(Tile tile)
        {
            TileFlags mask = Watched;
            if (rockFullBreak == null) mask &= ~(TileFlags.RockFull | TileFlags.RockMid | TileFlags.RockLow);
            if (snowBreak == null) mask &= ~(TileFlags.Ice | TileFlags.ThickIce);
            if (vineBreak == null) mask &= ~TileFlags.Vine;
            return tile.Flags & mask;
        }

        public void Begin(Tile tile)
        {
            shown = Mine(tile);
            AnimationClip clip = ClipFor(shown);
            player.Play(clip, false);
            player.Speed = 0f;
        }

        AnimationClip ClipFor(TileFlags flags)
        {
            if ((flags & TileFlags.RockFull) != 0) return rockFullBreak;
            if ((flags & TileFlags.RockMid) != 0) return rockMidBreak;
            if ((flags & TileFlags.RockLow) != 0) return rockLowBreak;
            if ((flags & TileFlags.ThickIce) != 0) return snowThickBreak;
            if ((flags & TileFlags.Ice) != 0) return snowBreak;
            if ((flags & TileFlags.Vine) != 0) return vineBreak;
            return null;
        }

        public void Show(Tile tile)
        {
            AnimationClip breaking = ClipFor(shown);
            shown = Mine(tile);
            player.Speed = 1f;
            player.Play(breaking, false);
        }

        void Update()
        {
            if (!player.IsFinished) return;
            AnimationClip next = ClipFor(shown);
            if (next == null)
            {
                Destroy(gameObject);
                return;
            }
            if (player.Current == next && player.Speed == 0f) return;
            player.Play(next, false);
            player.Speed = 0f;
        }
    }
}
