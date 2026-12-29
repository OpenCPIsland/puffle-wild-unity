using UnityEngine;

namespace PuffleWild
{
    public class LineBeam : MonoBehaviour
    {
        const float ShotSpeed = 25f;

        [SerializeField] Transform turn;
        [SerializeField] Transform firstEnd;
        [SerializeField] Transform secondEnd;

        float age;
        float reach;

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
            Travel();
        }
    }
}
