using System;
using System.Collections;
using UnityEngine;

namespace PuffleWild
{
    public static class Tween
    {
        public static IEnumerator Run(float seconds, Action<float> step)
        {
            float time = 0f;
            while (time < seconds)
            {
                step(time / seconds);
                yield return null;
                time += Time.deltaTime;
            }
            step(1f);
        }

        public static IEnumerator Move(Transform t, Vector3 to, float seconds)
        {
            Vector3 from = t.position;
            return Run(seconds, k => { if (t != null) t.position = Vector3.LerpUnclamped(from, to, k); });
        }

        public static IEnumerator Scale(Transform t, float from, float to, float seconds)
        {
            return Run(seconds, k => { if (t != null) t.localScale = Vector3.one * Mathf.LerpUnclamped(from, to, k); });
        }

        public static float EaseOut(float k)
        {
            return 1f - (1f - k) * (1f - k);
        }

        public static float EaseInOut(float k)
        {
            return k * k * (3f - 2f * k);
        }

        public static float Spring(float k)
        {
            const float decay = 6.9078f, swing = 11.9647f;
            return k >= 1f ? 1f : 1f - Mathf.Exp(-decay * k) * (Mathf.Cos(swing * k) + (decay - 0.5f) / swing * Mathf.Sin(swing * k));
        }

        public static float Bounce(float k)
        {
            return k < 0.6f ? Mathf.Lerp(0f, 1.15f, k / 0.6f) : Mathf.Lerp(1.15f, 1f, (k - 0.6f) / 0.4f);
        }
    }
}
