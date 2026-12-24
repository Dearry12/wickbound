using UnityEngine;
using UnityEngine.InputSystem;

// Satu tempat untuk membaca keyboard dan controller.
// Script lain cukup bertanya "apakah Dash ditekan?", tanpa tahu tombolnya.
public static class KindlerInput
{
    private const float StickDeadZone = 0.35f;
    private const float StickUpThreshold = 0.6f;

    // Benar selama menu pause terbuka: Kindler tidak menerima tombol apa pun.
    public static bool IsBlocked { get; set; }

    private static bool usingGamepad;

    // Alat yang terakhir dipakai pemain, untuk memilih ikon tombol yang benar.
    public static bool UsingGamepad
    {
        get
        {
            if (Keyboard.current != null && Keyboard.current.anyKey.isPressed) usingGamepad = false;

            var gamepad = Gamepad.current;
            if (gamepad == null) usingGamepad = false;
            else if (gamepad.leftStick.ReadValue().magnitude > StickDeadZone || gamepad.dpad.IsPressed() ||
                gamepad.buttonSouth.isPressed || gamepad.buttonEast.isPressed || gamepad.buttonWest.isPressed || gamepad.buttonNorth.isPressed ||
                gamepad.rightShoulder.isPressed || gamepad.rightTrigger.isPressed) usingGamepad = true;

            return usingGamepad;
        }
    }

    // -1 ke kiri, 0 diam, 1 ke kanan.
    public static float Move
    {
        get
        {
            float move = 0f;
            if (IsBlocked) return move;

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

    public static bool UpHeld => !IsBlocked && (
        (Keyboard.current != null && Keyboard.current.wKey.isPressed) ||
        (Gamepad.current != null && (Gamepad.current.leftStick.y.ReadValue() > StickUpThreshold || Gamepad.current.dpad.up.isPressed)));

    public static bool DownHeld => !IsBlocked && (
        (Keyboard.current != null && Keyboard.current.sKey.isPressed) ||
        (Gamepad.current != null && (Gamepad.current.leftStick.y.ReadValue() < -StickUpThreshold || Gamepad.current.dpad.down.isPressed)));

    public static bool JumpHeld => !IsBlocked && (
        (Keyboard.current != null && Keyboard.current.spaceKey.isPressed) ||
        (Gamepad.current != null && Gamepad.current.buttonSouth.isPressed));

    public static bool JumpPressed => !IsBlocked && (
        (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) ||
        (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame));

    public static bool DashPressed => !IsBlocked && (
        (Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame) ||
        (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame));

    public static bool InteractPressed => !IsBlocked && (
        (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) ||
        (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame));

    public static bool StrikePressed => !IsBlocked && (
        (Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame) ||
        (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame));

    public static bool StrikeHeld => !IsBlocked && (
        (Keyboard.current != null && Keyboard.current.jKey.isPressed) ||
        (Gamepad.current != null && Gamepad.current.buttonWest.isPressed));

    public static bool ThrowPressed => !IsBlocked && (
        (Keyboard.current != null && Keyboard.current.lKey.wasPressedThisFrame) ||
        (Gamepad.current != null && Gamepad.current.rightShoulder.wasPressedThisFrame));

    public static bool WildfirePressed => !IsBlocked && (
        (Keyboard.current != null && Keyboard.current.iKey.wasPressedThisFrame) ||
        (Gamepad.current != null && Gamepad.current.rightTrigger.wasPressedThisFrame));

    // Tidak ikut diblokir, karena dipakai juga untuk menutup menu pause.
    public static bool PausePressed =>
        (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
        (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
}
