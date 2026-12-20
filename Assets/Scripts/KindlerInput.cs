using UnityEngine;
using UnityEngine.InputSystem;

// Satu tempat untuk membaca keyboard dan controller.
// Script lain cukup bertanya "apakah Dash ditekan?", tanpa tahu tombolnya.
public static class KindlerInput
{
    private const float StickDeadZone = 0.35f;
    private const float StickUpThreshold = 0.6f;

    // -1 ke kiri, 0 diam, 1 ke kanan.
    public static float Move
    {
        get
        {
            float move = 0f;

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.aKey.isPressed) move -= 1f;
                if (keyboard.dKey.isPressed) move += 1f;
            }

            var gamepad = Gamepad.current;
            if (gamepad != null && move == 0f)
            {
                float x = gamepad.leftStick.x.ReadValue() + gamepad.dpad.x.ReadValue();
                if (Mathf.Abs(x) > StickDeadZone) move = Mathf.Sign(x);
            }

            return move;
        }
    }

    public static bool UpHeld =>
        (Keyboard.current != null && Keyboard.current.wKey.isPressed) ||
        (Gamepad.current != null && (Gamepad.current.leftStick.y.ReadValue() > StickUpThreshold || Gamepad.current.dpad.up.isPressed));

    public static bool JumpHeld =>
        (Keyboard.current != null && Keyboard.current.spaceKey.isPressed) ||
        (Gamepad.current != null && Gamepad.current.buttonSouth.isPressed);

    public static bool JumpPressed =>
        (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) ||
        (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);

    public static bool DashPressed =>
        (Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame) ||
        (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);

    public static bool InteractPressed =>
        (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) ||
        (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame);

    public static bool StrikePressed =>
        (Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame) ||
        (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame);
}