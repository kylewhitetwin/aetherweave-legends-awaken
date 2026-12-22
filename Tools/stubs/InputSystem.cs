// Minimal stand-ins for the Input System package, so Pad.cs compiles in the check with -define:ENABLE_INPUT_SYSTEM.
namespace UnityEngine.InputSystem.Controls
{
    public class ButtonControl { public bool isPressed; public bool wasPressedThisFrame; public bool wasReleasedThisFrame; public float ReadValue() { return 0f; } }
    public class StickControl { public UnityEngine.Vector2 ReadValue() { return new UnityEngine.Vector2(); } }
    public class DpadControl { public ButtonControl up, down, left, right; }
}
namespace UnityEngine.InputSystem.Layouts
{
    public struct InputDeviceDescription { public string manufacturer, product, interfaceName; }
}
namespace UnityEngine.InputSystem
{
    using UnityEngine.InputSystem.Controls;
    public class InputDevice { public string name, displayName, layout; public Layouts.InputDeviceDescription description; }
    public class Gamepad : InputDevice
    {
        public static Gamepad current;
        public ButtonControl buttonSouth, buttonEast, buttonWest, buttonNorth, startButton, selectButton, leftStickButton, rightStickButton, leftShoulder, rightShoulder, leftTrigger, rightTrigger;
        public StickControl leftStick, rightStick;
        public DpadControl dpad;
        public void SetMotorSpeeds(float low, float high) { }
        public void ResetHaptics() { }
    }
}
