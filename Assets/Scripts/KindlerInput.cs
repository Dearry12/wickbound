using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.XInput;

// Satu tempat untuk membaca keyboard dan controller.
// Script lain cukup bertanya "apakah Dash ditekan?", tanpa tahu tombolnya.
public static class KindlerInput
{
    private const float StickDeadZone = 0.2f;

    // Lebih besar dari zona mati, supaya jempol yang sedikit miring saat berjalan
    // tidak mengubah Strike biasa menjadi Up Strike atau Plunge Strike.
    private const float VerticalThreshold = 0.5f;

    // Alat lama harus diam selama ini sebelum ikonnya berganti, jadi ikon tidak berkedip.
    private const float DeviceSwitchDelay = 0.3f;

    public static bool IsPaused { get; set; }   // diatur oleh PauseMenu
    public static bool IsWatching { get; set; } // diatur oleh PowerMoment

    // Diatur oleh KindlerPass. Arah yang ditekan setelah ini memilih senjata.
    // Arah yang sudah ditahan sebelumnya tetap menjadi arah lari sampai dilepas.
    public static bool IsChoosing { get; private set; }
    private static float carriedMove;
    private static Vector2 carriedAim;

    // Kindler tidak menerima tombol apa pun.
    public static bool IsBlocked => IsPaused || IsWatching;

    // Alat yang terakhir dipakai pemain, untuk memilih ikon tombol yang benar.
    public static bool UsingGamepad { get; private set; }

    // Merek controller yang terakhir dipakai. Tetap diingat walaupun pemain pindah ke keyboard.
    public static InputDeviceKind GamepadKind { get; private set; } = InputDeviceKind.OtherGamepad;

    // Controller yang sedang dipakai bermain. Hanya kalau yang ini tercabut permainan berhenti.
    public static Gamepad ActiveGamepad { get; private set; }

    public static InputDeviceKind Device => UsingGamepad ? GamepadKind : InputDeviceKind.Keyboard;

    private static float keyboardUsedAt;
    private static float gamepadUsedAt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Begin()
    {
        IsPaused = false;
        IsWatching = false;
        IsChoosing = false;
        UsingGamepad = false;
        GamepadKind = Gamepad.current != null ? KindOf(Gamepad.current) : InputDeviceKind.OtherGamepad;
        keyboardUsedAt = gamepadUsedAt = float.NegativeInfinity;

        InputSystem.onAfterUpdate -= TrackDevice;
        InputSystem.onAfterUpdate += TrackDevice;
    }

    private static void TrackDevice()
    {
        float now = Time.unscaledTime;
        Gamepad gamepad = Gamepad.current;

        if (Keyboard.current != null && Keyboard.current.anyKey.isPressed) keyboardUsedAt = now;
        if (gamepad != null && IsUsed(gamepad))
        {
            gamepadUsedAt = now;
            ActiveGamepad = gamepad;
            GamepadKind = KindOf(gamepad);
        }

        if (gamepad == null) UsingGamepad = false;
        else if (UsingGamepad && keyboardUsedAt == now && now - gamepadUsedAt > DeviceSwitchDelay) UsingGamepad = false;
        else if (!UsingGamepad && gamepadUsedAt == now && now - keyboardUsedAt > DeviceSwitchDelay) UsingGamepad = true;
    }

    private static bool IsUsed(Gamepad gamepad)
    {
        if (Stick(gamepad).magnitude > VerticalThreshold) return true;

        foreach (InputControl control in gamepad.allControls)
        {
            if (control is ButtonControl button && !button.synthetic && button.isPressed) return true;
        }

        return false;
    }

    // Nilai mentah, supaya zona matinya hanya satu: yang tertulis di atas.
    private static Vector2 Stick(Gamepad gamepad) => gamepad.leftStick.ReadUnprocessedValue();

    private static InputDeviceKind KindOf(Gamepad gamepad)
    {
        if (gamepad is DualShockGamepad) return InputDeviceKind.PlayStation;
        if (gamepad is XInputController) return InputDeviceKind.Xbox;

        string name = $"{gamepad.layout} {gamepad.description.manufacturer} {gamepad.description.product}".ToLowerInvariant();
        if (name.Contains("switch") || name.Contains("nintendo") || name.Contains("joy-con") || name.Contains("pro controller")) return InputDeviceKind.Nintendo;
        if (name.Contains("xbox")) return InputDeviceKind.Xbox;
        if (name.Contains("dualsense") || name.Contains("dualshock") || name.Contains("sony")) return InputDeviceKind.PlayStation;
        return InputDeviceKind.OtherGamepad;
    }

    // Menahan salah satunya melewati pembuka. Tetap terbaca selama kendali pemain diambil.
    public static bool SkipHeld =>
        (Keyboard.current != null && (Keyboard.current.spaceKey.isPressed || Keyboard.current.enterKey.isPressed || Keyboard.current.escapeKey.isPressed)) ||
        (Gamepad.current != null && (Gamepad.current.buttonSouth.isPressed || Gamepad.current.startButton.isPressed));

    // -1 ke kiri, 0 diam, 1 ke kanan.
    public static float Move
    {
        get
        {
            if (IsBlocked) return 0f;
            return IsChoosing ? carriedMove : HeldMove;
        }
    }

    private static float HeldMove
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
                float x = Stick(gamepad).x + gamepad.dpad.x.ReadValue();
                if (Mathf.Abs(x) > StickDeadZone) move = Mathf.Sign(x);
            }

            return move;
        }
    }

    public static bool UpHeld => !IsBlocked && !IsChoosing && (
        (Keyboard.current != null && Keyboard.current.wKey.isPressed) ||
        (Gamepad.current != null && (Stick(Gamepad.current).y > VerticalThreshold || Gamepad.current.dpad.up.isPressed)));

    public static bool DownHeld => !IsBlocked && !IsChoosing && (
        (Keyboard.current != null && Keyboard.current.sKey.isPressed) ||
        (Gamepad.current != null && (Stick(Gamepad.current).y < -VerticalThreshold || Gamepad.current.dpad.down.isPressed)));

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

    // Pass the Flame: ketuk untuk senjata berikutnya, tahan untuk memilih.
    public static bool PassPressed => !IsBlocked && (
        (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame) ||
        (Gamepad.current != null && Gamepad.current.leftShoulder.wasPressedThisFrame));

    public static bool PassHeld => !IsBlocked && (
        (Keyboard.current != null && Keyboard.current.qKey.isPressed) ||
        (Gamepad.current != null && Gamepad.current.leftShoulder.isPressed));

    // Wickline: ketuk untuk ditarik, tahan untuk berayun.
    public static bool LinePressed => !IsBlocked && !IsChoosing && (
        (Keyboard.current != null && Keyboard.current.uKey.wasPressedThisFrame) ||
        (Gamepad.current != null && Gamepad.current.leftTrigger.wasPressedThisFrame));

    public static bool LineHeld => !IsBlocked && (
        (Keyboard.current != null && Keyboard.current.uKey.isPressed) ||
        (Gamepad.current != null && Gamepad.current.leftTrigger.isPressed));

    // Arah yang ditunjuk pemain, atau nol. Dipakai saat memilih senjata.
    public static Vector2 Aim
    {
        get
        {
            Vector2 aim = Vector2.zero;
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.aKey.isPressed) aim.x -= 1f;
                if (keyboard.dKey.isPressed) aim.x += 1f;
                if (keyboard.sKey.isPressed) aim.y -= 1f;
                if (keyboard.wKey.isPressed) aim.y += 1f;
            }

            var gamepad = Gamepad.current;
            if (gamepad != null && aim == Vector2.zero) aim = Stick(gamepad) + gamepad.dpad.ReadValue();
            return aim.magnitude > VerticalThreshold ? aim.normalized : Vector2.zero;
        }
    }

    public static void BeginChoosing()
    {
        IsChoosing = true;
        carriedMove = HeldMove;
        carriedAim = new Vector2(carriedMove, HeldVertical);
    }

    public static void EndChoosing()
    {
        IsChoosing = false;
    }

    // Arah baru untuk memilih senjata, atau nol. Dipanggil setiap frame selama memilih.
    public static Vector2 ReadChoice()
    {
        // Begitu dilepas atau dibalik, sebuah arah tidak lagi dibawa: tekanan berikutnya adalah pilihan.
        if (HeldMove != carriedMove) carriedMove = 0f;
        if (!IsHeld(Vector2.right * carriedAim.x)) carriedAim.x = 0f;
        if (!IsHeld(Vector2.up * carriedAim.y)) carriedAim.y = 0f;

        Vector2 choice = Vector2.zero;
        foreach (Vector2 direction in Directions)
        {
            bool isCarried = direction == Vector2.right * carriedAim.x || direction == Vector2.up * carriedAim.y;
            if (!isCarried && IsHeld(direction)) choice += direction;
        }

        return choice.normalized;
    }

    private static readonly Vector2[] Directions = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };

    private static float HeldVertical => IsHeld(Vector2.up) ? 1f : IsHeld(Vector2.down) ? -1f : 0f;

    // Stik hanya dihitung untuk satu arah, yaitu yang paling dekat.
    private static bool IsHeld(Vector2 direction)
    {
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (direction.x < 0f && keyboard.aKey.isPressed) return true;
            if (direction.x > 0f && keyboard.dKey.isPressed) return true;
            if (direction.y < 0f && keyboard.sKey.isPressed) return true;
            if (direction.y > 0f && keyboard.wKey.isPressed) return true;
        }

        var gamepad = Gamepad.current;
        if (gamepad == null || direction == Vector2.zero) return false;

        Vector2 aim = Stick(gamepad) + gamepad.dpad.ReadValue();
        return Vector2.Dot(aim, direction) > Mathf.Max(VerticalThreshold, aim.magnitude * 0.7f);
    }

    // Dua tombol menu ini tidak ikut diblokir, karena dipakai saat menu terbuka.
    public static bool PausePressed =>
        (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
        (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);

    // Tombol apa pun, untuk melewati momen singkat.
    public static bool AnyPressed
    {
        get
        {
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
            if (Gamepad.current == null) return false;

            foreach (InputControl control in Gamepad.current.allControls)
            {
                if (control is ButtonControl button && !button.synthetic && button.wasPressedThisFrame) return true;
            }

            return false;
        }
    }

    public static bool BackPressed =>
        (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
        (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
}
