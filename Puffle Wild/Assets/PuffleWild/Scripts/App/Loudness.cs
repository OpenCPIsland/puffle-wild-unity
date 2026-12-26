using UnityEngine;

namespace PuffleWild
{
    [RequireComponent(typeof(AudioListener))]
    public class Loudness : MonoBehaviour
    {
        const float Ceiling = 0.97f;
        const float Recovery = 0.00005f;

        public float Gain { get; set; } = 1f;

        float limit = 1f;

        void OnAudioFilterRead(float[] data, int channels)
        {
            float gain = Gain;
            for (int i = 0; i + channels <= data.Length; i += channels)
            {
                float peak = 0f;
                for (int c = 0; c < channels; c++) peak = Mathf.Max(peak, Mathf.Abs(data[i + c]) * gain);
                limit += (1f - limit) * Recovery;
                if (peak * limit > Ceiling) limit = Ceiling / peak;
                for (int c = 0; c < channels; c++) data[i + c] *= gain * limit;
            }
        }
    }
}
