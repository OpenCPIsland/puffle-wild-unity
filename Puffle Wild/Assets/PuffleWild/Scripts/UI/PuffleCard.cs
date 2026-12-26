using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PuffleWild
{
    [RequireComponent(typeof(Button))]
    public class PuffleCard : MonoBehaviour, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] PuffleFace face;

        PuffleSelectScreen owner;
        ScrollRect scroll;
        bool lifting;

        public PuffleData Data { get; private set; }

        public void Setup(PuffleData data, PuffleSelectScreen screen)
        {
            Data = data;
            owner = screen;
            face.Setup(data);
            scroll = GetComponentInParent<ScrollRect>();
            GetComponent<Button>().onClick.AddListener(() => owner.Tap(Data));
        }

        public bool Available { get; private set; } = true;

        public void Show(TextTable texts, bool available, bool chosen)
        {
            Available = available;
            face.Show(texts, available, chosen);
        }

        public void OnInitializePotentialDrag(PointerEventData e)
        {
            scroll.OnInitializePotentialDrag(e);
        }

        public void OnBeginDrag(PointerEventData e)
        {
            Vector2 d = e.position - e.pressPosition;
            lifting = Available && d.x < 0f && Mathf.Abs(d.x) > Mathf.Abs(d.y);
            if (lifting) owner.BeginDrag(Data);
            else scroll.OnBeginDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (lifting) owner.Drag(e);
            else scroll.OnDrag(e);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (lifting) owner.EndDrag(e);
            else scroll.OnEndDrag(e);
            lifting = false;
        }
    }
}
