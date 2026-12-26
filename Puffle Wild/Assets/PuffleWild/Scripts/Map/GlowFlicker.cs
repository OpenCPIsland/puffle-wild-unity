using UnityEngine;

namespace PuffleWild
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class GlowFlicker : MonoBehaviour
    {
        const float StepTime = 1f / 60f;
        const int StepsPerChange = 30;

        SpriteRenderer picture;
        float size;
        float phase;
        float speed;
        float wait;
        int step;

        public void Setup(float scale)
        {
            picture = GetComponent<SpriteRenderer>();
            size = scale;
            Flicker();
        }

        void Update()
        {
            wait += Mathf.Min(Time.deltaTime, 0.1f);
            while (wait >= StepTime)
            {
                wait -= StepTime;
                step = (step + 1) % StepsPerChange;
                if (step == 0) speed = Random.Range(1, 6) * 0.1f;
                phase = (phase + 0.02f + speed * 0.05f) % (Mathf.PI * 0.5f - speed);
            }
            Flicker();
        }

        void Flicker()
        {
            float light = Mathf.Cos(speed * 0.5f + phase - Mathf.PI * 0.25f);
            picture.color = new Color(1f, 1f, 1f, light * 0.75f);
            transform.localScale = new Vector3(size * (2f - light), size * (2f - light), 1f);
        }
    }
}
