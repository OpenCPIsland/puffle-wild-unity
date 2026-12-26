using UnityEngine;

namespace PuffleWild
{
    public class MapWalker : MonoBehaviour
    {
        public const float Tilt = 33.75f;

        [SerializeField] ClipPlayer player;
        [SerializeField] AnimationClip[] idles;
        [SerializeField] AnimationClip walk;
        [SerializeField] Transform turn;
        [SerializeField] Sound stepSound = Sound.Footstep;
        [SerializeField] float stepTime = 0.3f;

        public bool OnWood { get; set; }

        bool walking;
        float nextStep;
        float facing;

        void OnEnable()
        {
            Idle();
        }

        void Idle()
        {
            if (idles.Length > 0) player.Play(idles[Random.value < 0.75f ? 0 : Random.Range(0, idles.Length)], false);
        }

        public void Place(Vector3 p)
        {
            transform.position = p;
            StopWalking();
            facing = 0f;
        }

        public void StartWalking()
        {
            walking = true;
            nextStep = 0f;
            player.Play(walk, true);
        }

        public void StepTo(Vector3 p)
        {
            Vector3 d = p - transform.position;
            if (d.sqrMagnitude > 0.000001f) facing = Mathf.Atan2(-d.x, -d.y) * Mathf.Rad2Deg;
            transform.position = p;
        }

        public void StopWalking()
        {
            walking = false;
            facing = 0f;
            Idle();
        }

        void Update()
        {
            if (!walking)
            {
                if (player.IsFinished) Idle();
            }
            else
            {
                nextStep -= Time.deltaTime;
                if (nextStep <= 0f)
                {
                    nextStep = stepTime;
                    Sounds.Play(OnWood ? Sound.WoodFootstep : stepSound);
                }
            }
            turn.localRotation = Quaternion.Euler(-Tilt, 0f, 0f) * Quaternion.Euler(0f, facing, 0f);
        }
    }
}
