using System;
using UnityEngine;

// Urutannya sama dengan urutan gambar di ButtonIcons.asset.
public enum GameAction { Move, Up, Down, Jump, Dash, Strike, Interact, EmberThrow, Wildfire, Pause, Pass, Line }

public enum InputDeviceKind { Keyboard, Xbox, PlayStation, Nintendo, OtherGamepad }

// Gambar tombol untuk setiap alat. Controller yang tidak dikenal memakai gambar letak tombolnya.
[CreateAssetMenu(menuName = "Wickbound/Button Icons")]
public class ButtonIcons : ScriptableObject
{
    [Serializable]
    private struct Set
    {
        public InputDeviceKind device;
        public Sprite[] icons;
    }

    [SerializeField] private Set[] sets;

    private static ButtonIcons instance;

    public static Sprite Get(GameAction action, InputDeviceKind device)
    {
        if (instance == null) instance = Resources.Load<ButtonIcons>("ButtonIcons");

        foreach (Set set in instance.sets)
        {
            if (set.device == device) return set.icons[(int)action];
        }

        return null;
    }
}
