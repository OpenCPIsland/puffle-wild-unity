using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PuffleWild
{
    [RequireComponent(typeof(Button))]
    public class PressButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] Sound sound = Sound.Button;
        [SerializeField] RectTransform face;
        [SerializeField] bool still;

        float target = 1f;
        float now = 1f;
        bool chosen;
        static bool steering;

        void Awake()
        {
            GetComponent<Button>().onClick.AddListener(() => Sounds.Play(sound));
            if (face == null) face = (RectTransform)transform;
        }

        void OnDisable()
        {
            target = now = 1f;
            chosen = false;
            if (face != null) face.localScale = Vector3.one;
        }

        public void OnPointerDown(PointerEventData e)
        {
            steering = false;
            target = 0.92f;
        }

        public void OnPointerUp(PointerEventData e)
        {
            target = 1f;
        }

        public void OnSelect(BaseEventData e)
        {
            if (e is AxisEventData) steering = true;
            chosen = steering && !(e is PointerEventData);
        }

        public void OnDeselect(BaseEventData e)
        {
            chosen = false;
        }

        void Update()
        {
            if (still)
            {
                face.localScale = Vector3.one * (chosen ? 1.08f : 1f);
                return;
            }
            float goal = target * (chosen ? 1.08f : 1f);
            now = Mathf.MoveTowards(now, goal, Time.unscaledDeltaTime * 2f);
            face.localScale = new Vector3(now, now, 1f);
        }
    }
}
