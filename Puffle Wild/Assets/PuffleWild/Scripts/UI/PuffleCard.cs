using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PuffleWild
{
    [RequireComponent(typeof(Button))]
    public class PuffleCard : MonoBehaviour, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, ISubmitHandler
    {
        const float LeaveTime = 0.15f;
        const float ReturnTime = 0.45f;
        const float FadedLabel = 0.45f;

        [SerializeField] PuffleFace face;
        [SerializeField] Image picture;
        [SerializeField] Image faded;
        [SerializeField] TMP_Text label;

        PuffleSelectScreen owner;
        ScrollRect scroll;
        Coroutine fade;
        float shown = 1f;
        bool lifting;

        public PuffleData Data { get; private set; }
        public bool InMenu { get; private set; } = true;

        public void Setup(PuffleData data, PuffleSelectScreen screen)
        {
            Data = data;
            owner = screen;
            face.Setup(data);
            faded.sprite = data.lockedIcon;
            scroll = GetComponentInParent<ScrollRect>(true);
        }

        public void Show(TextTable texts, bool inMenu, bool instant)
        {
            face.Show(texts, true, false);
            if (InMenu == inMenu && !instant) return;
            InMenu = inMenu;
            if (fade != null) StopCoroutine(fade);
            fade = null;
            float from = shown, to = inMenu ? 1f : 0f;
            if (instant) Fade(to);
            else fade = StartCoroutine(Tween.Run(inMenu ? ReturnTime : LeaveTime, k => Fade(Mathf.Lerp(from, to, Tween.EaseInOut(k)))));
        }

        void Fade(float amount)
        {
            shown = amount;
            picture.color = new Color(1f, 1f, 1f, amount);
            faded.color = new Color(1f, 1f, 1f, 1f - amount);
            label.alpha = Mathf.Lerp(FadedLabel, 1f, amount);
        }

        bool PulledOut(Vector2 way)
        {
            if (scroll.content.rect.height <= scroll.viewport.rect.height) return true;
            return way.x < 0f && Mathf.Abs(way.x) * 1.5f >= Mathf.Abs(way.y);
        }

        public void OnInitializePotentialDrag(PointerEventData e)
        {
            scroll.OnInitializePotentialDrag(e);
        }

        public void OnBeginDrag(PointerEventData e)
        {
            e.eligibleForClick = false;
            lifting = InMenu && PulledOut(e.position - e.pressPosition) && owner.Lift(Data, e);
            if (!lifting) scroll.OnBeginDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (lifting) owner.Drag(e);
            else scroll.OnDrag(e);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (lifting) owner.Drop(e);
            else scroll.OnEndDrag(e);
            lifting = false;
        }

        public void OnSubmit(BaseEventData e)
        {
            owner.Send(Data);
        }
    }
}
