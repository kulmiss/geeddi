using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Geeddi
{
    /// <summary>
    /// One place that answers "what does the player want?".
    /// The touch buttons write into it, and the keyboard is read here for testing in the Editor:
    /// A/D or the arrow keys to walk, Space to jump, E to wake.
    /// </summary>
    public static class GameInput
    {
        public static bool LeftHeld, RightHeld;
        static bool jumpQueued, wakeQueued, backQueued;
        static int backFrame = -1;

        public static void PressJump() { jumpQueued = true; }
        public static void PressWake() { wakeQueued = true; }
        public static void PressBack() { backQueued = true; }

        public static void Reset()
        {
            LeftHeld = RightHeld = false;
            ForgetPresses();
        }

        /// <summary>Forgets quick taps. An arrow that is still held keeps working.</summary>
        public static void ForgetPresses() { jumpQueued = wakeQueued = false; }

        /// <summary>
        /// True once for each press of the back button. The game and the menus both ask, so the first
        /// one that uses a press takes it away from the other. Otherwise one press would pause the
        /// game and continue it again in the same moment.
        /// </summary>
        public static bool ConsumeBack()
        {
            bool pressed = backQueued || KeyBack() && backFrame != Time.frameCount;
            backQueued = false;
            if (pressed) backFrame = Time.frameCount;
            return pressed;
        }

        /// <summary>-1 for left, 1 for right, 0 for none.</summary>
        public static float Move
        {
            get
            {
                float m = (RightHeld ? 1f : 0f) - (LeftHeld ? 1f : 0f);
                m += KeyboardAxis();
                return Mathf.Clamp(m, -1f, 1f);
            }
        }

        /// <summary>True once for each press. Call it once per frame, from Update.</summary>
        public static bool ConsumeJump()
        {
            bool pressed = jumpQueued || KeyJump();
            jumpQueued = false;
            return pressed;
        }

        /// <summary>True once for each press. Call it once per frame, from Update.</summary>
        public static bool ConsumeWake()
        {
            bool pressed = wakeQueued || KeyWake();
            wakeQueued = false;
            return pressed;
        }

#if ENABLE_INPUT_SYSTEM
        static float KeyboardAxis()
        {
            var k = Keyboard.current;
            if (k == null) return 0f;
            float m = 0f;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) m -= 1f;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) m += 1f;
            return m;
        }

        static bool KeyJump()
        {
            var k = Keyboard.current;
            return k != null && (k.spaceKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame);
        }

        /// <summary>The Android back button, or Escape on a keyboard.</summary>
        static bool KeyBack()
        {
            var k = Keyboard.current;
            return k != null && k.escapeKey.wasPressedThisFrame;
        }

        static bool KeyWake()
        {
            var k = Keyboard.current;
            return k != null && k.eKey.wasPressedThisFrame;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        static float KeyboardAxis()
        {
            float m = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) m -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) m += 1f;
            return m;
        }

        static bool KeyJump()
        {
            return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
        }

        static bool KeyWake() { return Input.GetKeyDown(KeyCode.E); }
        static bool KeyBack() { return Input.GetKeyDown(KeyCode.Escape); }
#else
        static float KeyboardAxis() { return 0f; }
        static bool KeyJump() { return false; }
        static bool KeyWake() { return false; }
        static bool KeyBack() { return false; }
#endif
    }

    /// <summary>
    /// Unity 6 renamed Rigidbody2D.velocity to linearVelocity. This keeps the rest of the code
    /// the same on both names.
    /// </summary>
    public static class Body
    {
        public static Vector2 GetVelocity(Rigidbody2D rb)
        {
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }

        public static void SetVelocity(Rigidbody2D rb, Vector2 v)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = v;
#else
            rb.velocity = v;
#endif
        }
    }
}
