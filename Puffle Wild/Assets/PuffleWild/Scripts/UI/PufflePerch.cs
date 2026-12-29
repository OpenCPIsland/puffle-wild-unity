using UnityEngine;
using UnityEngine.EventSystems;

namespace PuffleWild
{
    public class PufflePerch : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler, ISubmitHandler
    {
        [SerializeField] GameObject target;

        PuffleSelectScreen owner;
        int slot;
        bool lifting;

        public void Setup(PuffleSelectScreen screen, int number)
        {
            owner = screen;
            slot = number;
        }

        public void Show(bool empty)
        {
            target.SetActive(empty);
        }

        public void OnBeginDrag(PointerEventData e)
        {
            e.eligibleForClick = false;
            lifting = owner.LiftFrom(slot, e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (lifting) owner.Drag(e);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (lifting) owner.Drop(e);
            lifting = false;
        }

        public void OnPointerClick(PointerEventData e)
        {
            owner.Tickle(slot);
        }

        public void OnSubmit(BaseEventData e)
        {
            owner.TakeOff(slot);
        }
    }
}
