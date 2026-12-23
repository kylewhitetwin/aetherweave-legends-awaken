using Unity.Scripting.LifecycleManagement;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Aetherweave
{
    /// <summary>
    /// Game controllers (owner's plan, 20 Dec, "Controller support: plan for the city"): Xbox, PlayStation, Switch-style
    /// and generic pads, on PC and over Bluetooth on Android. Reads the pad through the new Input System (Project Settings:
    /// Active Input Handling = Both, so the old touch, mouse and keyboard code is untouched). Polled once a frame by GameRoot.
    /// Buttons are by position: A = the bottom face button, B = right, X = left, Y = top, whatever the pad prints on them.
    /// Without the Input System (ENABLE_INPUT_SYSTEM unset) everything here reads as "no pad".
    /// </summary>
    public static partial class Pad
    {
        public enum Kind { Xbox, PlayStation, Switch, Generic }

        /// <summary>A pad is plugged in or paired.</summary>
        [AutoStaticsCleanup] public static bool Connected { get; private set; }
        /// <summary>The pad was the last thing used (touching the screen, the mouse or the keyboard switches this off): prompts show its buttons.</summary>
        [AutoStaticsCleanup] public static bool Active { get; private set; }
        [AutoStaticsCleanup] public static Kind Type { get; private set; }

        [AutoStaticsCleanup] public static Vector2 Move { get; private set; }
        [AutoStaticsCleanup] public static Vector2 Look { get; private set; }
        [AutoStaticsCleanup] public static bool Run { get; private set; }
        /// <summary>Pressed this frame.</summary>
        [AutoStaticsCleanup] public static bool A, B, X, Y, Start;
        /// <summary>Menu steps this frame from the d-pad alone, with hold-to-repeat: -1, 0 or 1 (up is +1).</summary>
        [AutoStaticsCleanup] public static int DpadX, DpadY;
        /// <summary>Menu steps from the d-pad or the left stick.</summary>
        [AutoStaticsCleanup] public static int NavX, NavY;

        [AutoStaticsCleanup] static int polled = -1;
        [AutoStaticsCleanup] static float rumbleUntil;
        [AutoStaticsCleanup] static int heldX, heldY; [AutoStaticsCleanup] static float repeatAt;
        [AutoStaticsCleanup] static int sHeldX, sHeldY; [AutoStaticsCleanup] static float sRepeatAt;
        const float Dead = 0.2f;

        public static void Poll()
        {
            if (polled == Time.frameCount) return;
            polled = Time.frameCount;
            A = B = X = Y = Start = false; DpadX = DpadY = NavX = NavY = 0;
            Move = Look = Vector2.zero; Run = false;
#if ENABLE_INPUT_SYSTEM
            var g = Gamepad.current;
            Connected = g != null;
            if (g == null) { Active = false; rumbleUntil = 0f; return; }
            Type = KindOf(g);
            A = g.buttonSouth.wasPressedThisFrame; B = g.buttonEast.wasPressedThisFrame;
            X = g.buttonWest.wasPressedThisFrame; Y = g.buttonNorth.wasPressedThisFrame;
            Start = g.startButton.wasPressedThisFrame;
            Move = Shape(g.leftStick.ReadValue());
            Look = Shape(g.rightStick.ReadValue());
            Run = g.leftStickButton.isPressed || g.rightTrigger.ReadValue() > 0.5f;

            int dx = (g.dpad.right.isPressed ? 1 : 0) - (g.dpad.left.isPressed ? 1 : 0);
            int dy = (g.dpad.up.isPressed ? 1 : 0) - (g.dpad.down.isPressed ? 1 : 0);
            Repeat(dx, dy, ref heldX, ref heldY, ref repeatAt, out DpadX, out DpadY);
            var ls = g.leftStick.ReadValue();
            int sx = ls.x > 0.6f ? 1 : ls.x < -0.6f ? -1 : 0, sy = ls.y > 0.6f ? 1 : ls.y < -0.6f ? -1 : 0;
            if (Mathf.Abs(ls.x) > Mathf.Abs(ls.y)) sy = 0; else sx = 0;   // the stronger direction only
            int nx, ny; Repeat(sx, sy, ref sHeldX, ref sHeldY, ref sRepeatAt, out nx, out ny);
            NavX = DpadX != 0 ? DpadX : nx; NavY = DpadY != 0 ? DpadY : ny;

            bool used = A || B || X || Y || Start || dx != 0 || dy != 0 || Move.sqrMagnitude > 0.09f || Look.sqrMagnitude > 0.09f
                        || g.rightTrigger.ReadValue() > 0.5f || g.leftShoulder.wasPressedThisFrame || g.rightShoulder.wasPressedThisFrame;
            if (used) Active = true;
            else if (Input.touchCount > 0 || Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)) Active = false;
            else
            {
                bool key;
                try { key = Input.anyKeyDown; } catch (System.InvalidOperationException) { key = false; }
                if (key) Active = false;
            }

            if (rumbleUntil > 0f && Time.unscaledTime >= rumbleUntil) { rumbleUntil = 0f; g.ResetHaptics(); }
#else
            Connected = false; Active = false;
#endif
        }

        static Vector2 Shape(Vector2 v)
        {
            float m = v.magnitude;
            if (m < Dead) return Vector2.zero;
            float k = Mathf.Min(1f, (m - Dead) / (1f - Dead));
            return v * (k / m);
        }

        /// <summary>A step on the first press, then again after 0.4 s held, then every 0.12 s.</summary>
        static void Repeat(int x, int y, ref int hx, ref int hy, ref float at, out int ox, out int oy)
        {
            ox = oy = 0;
            if (x == 0 && y == 0) { hx = hy = 0; return; }
            if (x != hx || y != hy) { hx = x; hy = y; at = Time.unscaledTime + 0.4f; ox = x; oy = y; return; }
            if (Time.unscaledTime >= at) { at = Time.unscaledTime + 0.12f; ox = x; oy = y; }
        }

#if ENABLE_INPUT_SYSTEM
        static Kind KindOf(Gamepad g)
        {
            string s = ((g.layout ?? "") + " " + (g.displayName ?? "") + " " + (g.description.manufacturer ?? "") + " " + (g.description.product ?? "")).ToLowerInvariant();
            if (s.Contains("dualshock") || s.Contains("dualsense") || s.Contains("sony") || s.Contains("playstation") || s.Contains("wireless controller")) return Kind.PlayStation;
            if (s.Contains("switch") || s.Contains("nintendo") || s.Contains("pro controller") || s.Contains("joy-con")) return Kind.Switch;
            if (s.Contains("xinput") || s.Contains("xbox") || s.Contains("microsoft")) return Kind.Xbox;
            return Kind.Generic;
        }
#endif

        /// <summary>What the pad in use prints on a face button: which is 'A' (bottom), 'B' (right), 'X' (left) or 'Y' (top).
        /// PlayStation's shapes are spelled out, since the game's fonts may not have the symbols.</summary>
        public static string Name(char which)
        {
            switch (Type)
            {
                case Kind.PlayStation: return which == 'A' ? "Cross" : which == 'B' ? "Circle" : which == 'X' ? "Square" : "Triangle";
                case Kind.Switch: return which == 'A' ? "B" : which == 'B' ? "A" : which == 'X' ? "Y" : "X";
                default: return which.ToString();
            }
        }

        /// <summary>The prompt suffix: "  (A)" with a pad in use, "  (E)" style on a computer keyboard, nothing on a phone's screen.</summary>
        public static string Key(string keyboard, char which)
        {
            if (Active) return "  (" + Name(which) + ")";
            return Application.isMobilePlatform || string.IsNullOrEmpty(keyboard) ? "" : "  (" + keyboard + ")";
        }

        /// <summary>A short buzz on the pad in use. Off with Vibration off in Settings or with Battery saver on.</summary>
        public static void Rumble(float low, float high, float seconds)
        {
#if ENABLE_INPUT_SYSTEM
            if (!Active || !Settings.Vibration || Settings.BatterySaver) return;
            var g = Gamepad.current;
            if (g == null) return;
            g.SetMotorSpeeds(Mathf.Clamp01(low), Mathf.Clamp01(high));
            rumbleUntil = Time.unscaledTime + seconds;
#endif
        }

        public static void PerfectHit() { Rumble(0.15f, 0.45f, 0.08f); }
        public static void ThroughTheRing() { Rumble(0.6f, 0.9f, 0.35f); }
        public static void BondUp() { Rumble(0.25f, 0.25f, 0.25f); }

        public static void StopRumble()
        {
#if ENABLE_INPUT_SYSTEM
            rumbleUntil = 0f;
            if (Gamepad.current != null) Gamepad.current.ResetHaptics();
#endif
        }
    }
}
