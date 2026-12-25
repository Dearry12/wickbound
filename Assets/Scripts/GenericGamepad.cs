using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

// Controller yang tidak dikenali Unity hanya terbaca sebagai "Joystick", dan game tidak mendengarnya.
// Untuk setiap joystick dibuat satu Gamepad tiruan yang menyalin stik dan tombolnya.
// Urutan tombolnya mengikuti kebanyakan controller tanpa merek, jadi bisa saja meleset di beberapa merek.
public static class GenericGamepad
{
    private static readonly GamepadButton[] Order =
    {
        GamepadButton.West, GamepadButton.South, GamepadButton.East, GamepadButton.North,
        GamepadButton.LeftShoulder, GamepadButton.RightShoulder, GamepadButton.LeftTrigger, GamepadButton.RightTrigger,
        GamepadButton.Select, GamepadButton.Start
    };

    private class Copy
    {
        public Gamepad gamepad;
        public ButtonControl[] buttons;
        public DpadControl hat;
        public GamepadState last;
    }

    private static readonly Dictionary<Joystick, Copy> copies = new Dictionary<Joystick, Copy>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Begin()
    {
        copies.Clear();
        InputSystem.onDeviceChange -= OnDeviceChange;
        InputSystem.onDeviceChange += OnDeviceChange;
        InputSystem.onAfterUpdate -= CopyAll;
        InputSystem.onAfterUpdate += CopyAll;

        foreach (Joystick joystick in new List<Joystick>(Joystick.all)) Add(joystick);
    }

    private static void OnDeviceChange(InputDevice device, InputDeviceChange change)
    {
        if (!(device is Joystick joystick)) return;

        if (change == InputDeviceChange.Added) Add(joystick);
        else if (change == InputDeviceChange.Removed && copies.TryGetValue(joystick, out Copy copy))
        {
            copies.Remove(joystick);
            InputSystem.RemoveDevice(copy.gamepad);
        }
    }

    private static void Add(Joystick joystick)
    {
        if (copies.ContainsKey(joystick)) return;

        var buttons = new ButtonControl[Order.Length];
        for (int i = 0; i < buttons.Length; i++)
        {
            // Tombol pertama joystick selalu bernama trigger.
            buttons[i] = i == 0 ? joystick.trigger : joystick.TryGetChildControl<ButtonControl>("button" + (i + 1));
        }

        copies[joystick] = new Copy
        {
            gamepad = InputSystem.AddDevice<Gamepad>(joystick.displayName),
            buttons = buttons,
            hat = joystick.TryGetChildControl<DpadControl>("hat")
        };
    }

    private static void CopyAll()
    {
        foreach (KeyValuePair<Joystick, Copy> pair in copies)
        {
            Copy copy = pair.Value;
            var state = new GamepadState { leftStick = pair.Key.stick.ReadValue() };

            for (int i = 0; i < Order.Length; i++)
            {
                if (copy.buttons[i] == null || !copy.buttons[i].isPressed) continue;

                if (Order[i] == GamepadButton.LeftTrigger) state.leftTrigger = 1f;
                else if (Order[i] == GamepadButton.RightTrigger) state.rightTrigger = 1f;
                else state = state.WithButton(Order[i]);
            }

            Vector2 hat = copy.hat != null ? copy.hat.ReadValue() : Vector2.zero;
            if (hat.x < -0.5f) state = state.WithButton(GamepadButton.DpadLeft);
            if (hat.x > 0.5f) state = state.WithButton(GamepadButton.DpadRight);
            if (hat.y < -0.5f) state = state.WithButton(GamepadButton.DpadDown);
            if (hat.y > 0.5f) state = state.WithButton(GamepadButton.DpadUp);

            if (IsSame(state, copy.last)) continue;

            copy.last = state;
            InputSystem.QueueStateEvent(copy.gamepad, state);
        }
    }

    private static bool IsSame(GamepadState a, GamepadState b) =>
        a.buttons == b.buttons && a.leftStick == b.leftStick && a.leftTrigger == b.leftTrigger && a.rightTrigger == b.rightTrigger;
}
