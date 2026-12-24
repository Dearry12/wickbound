using System;
using UnityEngine;
using UnityEngine.InputSystem;

[Serializable]
public struct Rumble
{
    [Range(0f, 1f)] public float heavy; // motor besar, terasa berat
    [Range(0f, 1f)] public float light; // motor kecil, terasa halus
    public float duration;
}

// Mengirim getaran ke controller dan menghentikannya tepat waktu, di menu maupun di dalam permainan.
public static class GamepadRumble
{
    private static float stopAt;

    // Kekuatan yang sedang dikirim. Nol berarti diam.
    public static Vector2 Current { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Begin()
    {
        Stop();
        InputSystem.onAfterUpdate -= StopWhenDone;
        InputSystem.onAfterUpdate += StopWhenDone;
        Application.quitting -= Stop;
        Application.quitting += Stop;
        Application.focusChanged -= OnFocusChanged;
        Application.focusChanged += OnFocusChanged;
    }

    public static void Play(Rumble rumble)
    {
        if (!GameSave.Data.vibration || !KindlerInput.UsingGamepad || Gamepad.current == null) return;

        // Getaran yang lebih lemah tidak memotong yang lebih kuat.
        var strength = new Vector2(rumble.heavy, rumble.light);
        if (strength.x + strength.y < Current.x + Current.y) return;

        // Waktu tanpa skala: hit stop tidak memperpanjang getarannya.
        stopAt = Time.unscaledTime + rumble.duration;
        Current = strength;
        Gamepad.current.SetMotorSpeeds(strength.x, strength.y);
    }

    public static void Stop()
    {
        Current = Vector2.zero;
        foreach (Gamepad gamepad in Gamepad.all) gamepad.ResetHaptics();
    }

    private static void StopWhenDone()
    {
        if (Current != Vector2.zero && Time.unscaledTime >= stopAt) Stop();
    }

    private static void OnFocusChanged(bool hasFocus)
    {
        if (!hasFocus) Stop();
    }
}
