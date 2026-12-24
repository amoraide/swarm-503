using Swarm.Simulation;
using UnityEngine;

namespace Swarm.Game
{
    /// <summary>
    /// Movement from a thumb, mouse or keyboard. A drag works like a joystick that appears where
    /// the thumb lands, and its centre follows a thumb that moves out of reach.
    /// </summary>
    public sealed class PlayerInput
    {
        private const float ReachOfShortSide = 0.13f;
        private const float DeadZone = 0.12f;
        private int finger = -1;

        /// <summary>Joystick radius in pixels.</summary>
        public static float Reach => Mathf.Min(Screen.width, Screen.height) * ReachOfShortSide;

        /// <summary>Direction to move in. Length is 0 to 1 when dragging.</summary>
        public Vector2 Move { get; private set; }

        public bool IsPressed { get; private set; }

        /// <summary>True in the frame in which any finger or the mouse button goes down.</summary>
        public bool Tapped { get; private set; }

        /// <summary>Where the last tap was, in screen pixels.</summary>
        public Vector2 TapPosition { get; private set; }

        /// <summary>True in the frame in which the P key goes down.</summary>
        public static bool PauseKey => Input.GetKeyDown(KeyCode.P);

        /// <summary>True in the frame in which Space or Enter goes down.</summary>
        public static bool RestartKeyDown =>
            Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);

        /// <summary>True while Space or Enter is held.</summary>
        public static bool RestartKeyHeld =>
            Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter);

        /// <summary>Joystick centre, in screen pixels.</summary>
        public Vector2 Centre { get; private set; }

        /// <summary>Current thumb position, in screen pixels.</summary>
        public Vector2 Thumb { get; private set; }

        /// <summary>Index of the number key pressed this frame (0 for "1"), or -1.</summary>
        public static int NumberKey()
        {
            for (int i = 0; i < Upgrades.MaxOffers; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>Call once a frame, before using the other members.</summary>
        public void Read()
        {
            ReadTap();
            bool wasPressed = IsPressed;
            int previousFinger = finger;
            IsPressed = TryGetPointer(out Vector2 position);
            if (!IsPressed)
            {
                Move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
                return;
            }

            Thumb = position;
            if (!wasPressed || finger != previousFinger)
            {
                Centre = position;
            }

            Vector2 offset = Vector2.ClampMagnitude(Thumb - Centre, Reach);
            Centre = Thumb - offset;
            Vector2 move = offset / Reach;
            Move = move.magnitude > DeadZone ? move : Vector2.zero;
        }

        // Any finger counts, since the first may still be holding the joystick.
        private void ReadTap()
        {
            Tapped = Input.touchCount == 0 && Input.GetMouseButtonDown(0);
            if (Tapped)
            {
                TapPosition = Input.mousePosition;
            }

            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began)
                {
                    Tapped = true;
                    TapPosition = touch.position;
                }
            }
        }

        // Stays with the finger that started the drag, so a second touch does not steal it.
        private bool TryGetPointer(out Vector2 position)
        {
            if (Input.touchCount == 0)
            {
                finger = -1;
                position = Input.mousePosition;
                return Input.GetMouseButton(0);
            }

            Touch touch = Input.GetTouch(0);
            for (int i = 1; i < Input.touchCount; i++)
            {
                Touch other = Input.GetTouch(i);
                if (other.fingerId == finger)
                {
                    touch = other;
                }
            }

            finger = touch.fingerId;
            position = touch.position;
            return touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled;
        }
    }
}
