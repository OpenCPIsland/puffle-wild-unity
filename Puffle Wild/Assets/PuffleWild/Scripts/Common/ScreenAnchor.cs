using UnityEngine;

namespace PuffleWild
{
    [ExecuteAlways]
    public class ScreenAnchor : MonoBehaviour
    {
        enum Kind
        {
            LeftEdge, CoverScreen
        }

        [SerializeField] Camera view;
        [SerializeField] Kind kind;
        [SerializeField] float offset;
        [SerializeField] Vector2 size = Vector2.one;

        void LateUpdate()
        {
            if (view == null) return;
            float h = view.orthographicSize, w = h * view.aspect;
            if (kind == Kind.LeftEdge)
            {
                Vector3 p = transform.position;
                p.x = view.transform.position.x - w + offset;
                transform.position = p;
                return;
            }
            float k = Mathf.Max(w * 2f / size.x, h * 2f / size.y);
            transform.localScale = new Vector3(k, k, 1f);
        }
    }
}
