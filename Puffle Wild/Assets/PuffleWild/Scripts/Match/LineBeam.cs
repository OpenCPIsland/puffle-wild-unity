using UnityEngine;

namespace PuffleWild
{
    public class LineBeam : MonoBehaviour
    {
        const float ShotSpeed = 25f;

        [SerializeField] Transform turn;
        [SerializeField] Transform firstEnd;
        [SerializeField] Transform secondEnd;
        [SerializeField] float seconds = 0.5f;

        float before;
        float after;
        float age;
        float reach;

        public void Play(Vector3 from, Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            turn.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            before = Vector2.Distance(from, a) + 0.5f;
            after = Vector2.Distance(from, b) + 0.5f;
            Apply();
        }

        public void Shoot(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            turn.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            reach = Vector2.Distance(from, to);
            Travel();
        }

        void Travel()
        {
            float head = age * ShotSpeed;
            secondEnd.localPosition = Vector3.right * Mathf.Min(head, reach);
            firstEnd.localPosition = Vector3.right * Mathf.Clamp(head - reach, 0f, reach);
            if (head >= reach * 2f) Destroy(gameObject);
        }

        void Update()
        {
            age += Time.deltaTime;
            if (reach > 0f)
            {
                Travel();
                return;
            }
            if (age >= seconds) Destroy(gameObject);
            else Apply();
        }

        void Apply()
        {
            float k = Mathf.Clamp01(age / (seconds * 0.35f));
            float thin = Mathf.Clamp01((seconds - age) / (seconds * 0.4f)) * (1f + 0.15f * Mathf.Sin(age * 60f));
            firstEnd.localPosition = Vector3.left * before * k;
            secondEnd.localPosition = Vector3.right * after * k;
            turn.localScale = new Vector3(1f, thin, 1f);
        }
    }
}
