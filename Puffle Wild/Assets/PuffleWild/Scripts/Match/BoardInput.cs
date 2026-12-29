using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace PuffleWild
{
    public class BoardInput : MonoBehaviour
    {
        const float SwipeDistance = 0.35f;

        [SerializeField] MatchGame game;
        [SerializeField] Board board;
        [SerializeField] PuffleStand stand;
        [SerializeField] Camera view;
        [SerializeField] Transform cursor;
        [SerializeField] InputActionAsset actions;

        InputAction move;
        InputAction grab;
        InputAction pause;
        InputAction[] powers;
        Tile held;
        Vector3 heldFrom;
        Vector2Int spot;
        bool cursorShown;
        bool stickCentered = true;

        void Awake()
        {
            InputActionMap map = actions.FindActionMap("Match", true);
            move = map.FindAction("Move", true);
            grab = map.FindAction("Grab", true);
            pause = map.FindAction("Pause", true);
            powers = new[] { map.FindAction("Puffle 1", true), map.FindAction("Puffle 2", true), map.FindAction("Puffle 3", true) };
        }

        void OnEnable()
        {
            actions.FindActionMap("Match").Enable();
            HideCursor();
        }

        void OnDisable()
        {
            actions.FindActionMap("Match").Disable();
            held = null;
        }

        void HideCursor()
        {
            cursorShown = false;
            if (cursor != null) cursor.gameObject.SetActive(false);
        }

        void Update()
        {
            if (pause.WasPressedThisFrame())
            {
                if (!game.Paused && !game.JustToggled) game.TogglePause();
                return;
            }
            if (!game.AcceptsInput)
            {
                held = null;
                return;
            }
            for (int i = 0; i < powers.Length; i++) if (powers[i].WasPressedThisFrame()) game.TapPuffle(i);
            PointerInput();
            ButtonInput();
        }

        void PointerInput()
        {
            Pointer pointer = Pointer.current;
            if (pointer == null) return;
            Vector3 world = view.ScreenToWorldPoint((Vector3)pointer.position.ReadValue() + Vector3.forward * 10f);
            if (pointer.press.wasPressedThisFrame)
            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
                HideCursor();
                int slot = stand.SlotUnder(world);
                if (slot >= 0)
                {
                    game.TapPuffle(slot);
                    return;
                }
                held = board.TileUnder(world);
                heldFrom = world;
            }
            if (held == null) return;
            if (!pointer.press.isPressed)
            {
                held = null;
                return;
            }
            Vector3 d = world - heldFrom;
            if (Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)) < SwipeDistance) return;
            if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) board.TrySwipe(held, d.x > 0f ? 1 : -1, 0);
            else board.TrySwipe(held, 0, d.y > 0f ? -1 : 1);
            held = null;
        }

        void ButtonInput()
        {
            Vector2 v = move.ReadValue<Vector2>();
            if (v.magnitude < 0.5f)
            {
                stickCentered = true;
                return;
            }
            if (!stickCentered) return;
            stickCentered = false;
            int dx = 0, dy = 0;
            if (Mathf.Abs(v.x) > Mathf.Abs(v.y)) dx = v.x > 0f ? 1 : -1;
            else dy = v.y > 0f ? -1 : 1;
            if (!cursorShown)
            {
                cursorShown = true;
                spot = new Vector2Int(board.Width / 2, board.Height / 2);
                cursor.gameObject.SetActive(true);
            }
            else if (grab.IsPressed())
            {
                if (board.TrySwipe(board.TileAt(spot.x, spot.y), dx, dy)) spot += new Vector2Int(dx, dy);
            }
            else
            {
                spot.x = Mathf.Clamp(spot.x + dx, 0, board.Width - 1);
                spot.y = Mathf.Clamp(spot.y + dy, 0, board.Height - 1);
            }
            Vector3 p = board.PositionOf(spot.x, spot.y);
            cursor.position = new Vector3(p.x, p.y, -9f);
        }
    }
}
