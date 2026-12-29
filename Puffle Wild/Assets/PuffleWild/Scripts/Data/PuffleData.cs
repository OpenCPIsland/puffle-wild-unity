using System;
using UnityEngine;

namespace PuffleWild
{
    [Serializable]
    public class PuffleProp
    {
        public GameObject prefab;
        public AnimationClip clip;
        public float visibleFrom;
    }

    [Serializable]
    public class PuffleSegment
    {
        public AnimationClip clip;
        public bool loop;
        public float hideAt = -1f;
        public PuffleProp[] props = new PuffleProp[0];
    }

    [Serializable]
    public class PuffleSequence
    {
        public PuffleSegment[] segments = new PuffleSegment[0];
        public bool IsEmpty => segments == null || segments.Length == 0;
    }

    [CreateAssetMenu(menuName = "Puffle Wild/Puffle")]
    public class PuffleData : ScriptableObject
    {
        public int id;
        public string nameKey;
        public string powerKey;
        public string chargeKey;
        public BerryColor eats;
        [Min(1)] public int berriesToCharge = 15;
        public PufflePower power;
        public GameObject prefab;
        public Sprite portrait;
        public Sprite icon;
        public Sprite selectedIcon;
        public Sprite lockedIcon;
        public Material chargedMaterial;
        public Sprite powerText;
        public string gunHead;
        public string gunMuzzle;
        public string sweepBone;
        public Vector2 counterSpot;
        public GameObject gridEffect;

        [Header("Animations")]
        public PuffleSequence idle;
        public PuffleSequence blink;
        public PuffleSequence lookAround;
        public PuffleSequence idleToEat;
        public PuffleSequence eat;
        public PuffleSequence eatToIdle;
        public PuffleSequence idleToCharged;
        public PuffleSequence charged;
        public PuffleSequence powerStart;
        public PuffleSequence powerAction;
        public PuffleSequence powerEnd;
        public PuffleSequence win;
        public PuffleSequence lose;
        public PuffleSequence tap;
        public PuffleSequence snuggle;
        public AnimationClip penguinSnuggle;

        [Header("Sounds")]
        public AudioClip chargedSound;
        public AudioClip chargedLoop;
        public AudioClip powerSound;
        public AudioClip[] tapSounds = new AudioClip[0];
    }
}
