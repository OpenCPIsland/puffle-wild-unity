using System;
using UnityEngine;
using UnityEngine.Audio;

namespace PuffleWild
{
    public enum Sound
    {
        NotAMatch, Match, MoveBerry, LineBlast, ZapBlast, SuperBlast, RockBreak, IceBreak, VineBreak,
        BerryFall, ShuffleOut, ShuffleIn, Hint, FeedPuffle, PuffleEat, PuffleNotReady, MovesWarning,
        TimeWarning, StarEarned, Praise, LevelStart, LevelWin, LevelFail, PuffleCelebrate,
        Button, SmallButton, Back, WindowOpen, WindowClose, PickPuffle, DropPuffle, SelectLevel, LevelUnlocked,
        LogoStinger, HandlerUp, HandlerDown, Footstep, PuffleHop, Congratulations, LevelLocked, PuffleWon, MapStar, GoalShown, WoodFootstep, PuffleSlot,
        None, PenguinJump
    }

    [Serializable]
    public class SoundEntry
    {
        public Sound sound;
        [Range(0f, 1f)] public float volume = 1f;
        public AudioClip[] clips = new AudioClip[0];
    }

    [CreateAssetMenu(menuName = "Puffle Wild/Sound Bank")]
    public class SoundBank : ScriptableObject
    {
        public SoundEntry[] sounds = new SoundEntry[0];
        public AudioClip titleMusic;
        [Range(0f, 1f)] public float musicVolume = 0.5f;
        [Range(1f, 5f)] public float loudness = 2.5f;

        [Header("Web builds")]
        public AudioMixerGroup webBoost;
        public AudioClip[] loudClips = new AudioClip[0];
    }
}
