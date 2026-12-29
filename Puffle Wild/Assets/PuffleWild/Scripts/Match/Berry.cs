using System.Collections;
using UnityEngine;

namespace PuffleWild
{
    [RequireComponent(typeof(ClipPlayer))]
    public class Berry : MonoBehaviour
    {
        [SerializeField] ClipPlayer player;
        [SerializeField] Transform model;
        [SerializeField] AnimationClip land;
        [SerializeField] AnimationClip hop;
        [SerializeField] AnimationClip blink;

        const float SpinSpeed = 8f * Mathf.Rad2Deg;
        const float GlowDepth = 0.55f;

        GameObject glow;
        bool spinning;
        bool hopping;
        float angle;

        public BerryColor Color { get; private set; }
        public BerryColor PaintedColor { get; private set; }
        public BerryPower Power { get; private set; }
        public bool Removing { get; private set; }
        public bool HasPower => Power != BerryPower.None;

        public void Setup(BerryColor color, BerryPower power, BerryColor painted)
        {
            Color = color;
            Power = power;
            PaintedColor = painted;
            if (color == BerryColor.Disco && blink != null) player.Play(blink, true);
        }

        public void SetPower(BerryPower power, GameObject glowPrefab)
        {
            Power = power;
            if (glow != null) Destroy(glow);
            glow = null;
            if (glowPrefab != null)
            {
                glow = Instantiate(glowPrefab, transform);
                glow.transform.localPosition = new Vector3(0f, 0f, -GlowDepth);
            }
            spinning = power == BerryPower.Row || power == BerryPower.Column;
        }

        public void Land()
        {
            if (Color != BerryColor.Disco && !Removing) player.Play(land, false);
        }

        public void Hop(bool repeat = false)
        {
            if (Removing || hopping) return;
            player.Play(hop, repeat);
            hopping = repeat;
        }

        public void StopHop()
        {
            if (!hopping) return;
            hopping = false;
            player.Stop();
        }

        public IEnumerator Appear(float delay)
        {
            transform.localScale = Vector3.zero;
            if (delay > 0f) yield return new WaitForSeconds(delay);
            yield return Tween.Scale(transform, 0f, 1.25f, 0.25f);
            yield return Tween.Scale(transform, 1.25f, 1f, 0.15f);
        }

        public IEnumerator Disappear(bool destroy)
        {
            Removing = destroy;
            if (destroy && Power == BerryPower.Area && glow != null) Destroy(glow);
            yield return Tween.Scale(transform, 1f, 1.25f, 0.15f);
            yield return Tween.Scale(transform, 1.25f, 0.01f, 0.25f);
            if (destroy) Destroy(gameObject);
        }

        void Update()
        {
            if (!spinning || model == null) return;
            angle = player.IsPlaying && player.Current == hop ? 0f : angle - SpinSpeed * Time.deltaTime;
            model.localRotation = Quaternion.Euler(Power == BerryPower.Row ? 0f : angle, Power == BerryPower.Row ? angle : 0f, 0f);
        }
    }
}
