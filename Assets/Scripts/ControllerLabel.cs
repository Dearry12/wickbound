using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XInput;
using UnityEngine.UI;

// Baris di Settings: nama controller yang terbaca, atau "not detected".
[RequireComponent(typeof(Text))]
public class ControllerLabel : MonoBehaviour
{
    private const int LongestName = 32;

    private Text label;
    private Gamepad shown;
    private bool isFirst = true;

    private void Update()
    {
        Gamepad current = Gamepad.current;
        if (!isFirst && current == shown) return;

        isFirst = false;
        shown = current;
        if (label == null) label = GetComponent<Text>();
        label.text = current == null ? GameText.Get(TextId.ControllerNone) : GameText.Get(TextId.ControllerName) + NameOf(current);
    }

    // Hanya huruf yang ada di font game.
    private static string NameOf(Gamepad gamepad)
    {
        string name = string.IsNullOrEmpty(gamepad.description.product) ? gamepad.displayName : gamepad.description.product;
        if (name == "Controller" && gamepad is XInputController) name = "Xbox Controller"; // macOS tidak menulis mereknya
        var clean = new StringBuilder();
        foreach (char letter in name)
        {
            if (clean.Length < LongestName && letter != '\n' && PixelText.HasLetter(letter)) clean.Append(letter);
        }

        return clean.ToString();
    }
}
