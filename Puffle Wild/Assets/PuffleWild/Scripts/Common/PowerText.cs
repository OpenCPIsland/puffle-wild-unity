using System.Collections;
using UnityEngine;

namespace PuffleWild
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class PowerText : MonoBehaviour
    {
        [SerializeField] float seconds = 1f;

        public void Show(Sprite text)
        {
            StartCoroutine(Fade(text));
        }

        IEnumerator Fade(Sprite text)
        {
            SpriteRenderer r = GetComponent<SpriteRenderer>();
            r.sprite = text;
            yield return Tween.Run(seconds, k => r.color = new Color(1f, 1f, 1f, 1f - k));
            Destroy(gameObject);
        }
    }
}
