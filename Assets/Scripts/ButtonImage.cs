using UnityEngine;
using UnityEngine.UI;

// Satu gambar tombol di halaman Controls: kolom keyboard, atau kolom controller sesuai mereknya.
[RequireComponent(typeof(Image))]
public class ButtonImage : MonoBehaviour
{
    [SerializeField] private GameAction action;
    [SerializeField] private bool isKeyboard;

    private Image image;

    private void Awake()
    {
        image = GetComponent<Image>();
    }

    private void Update()
    {
        Sprite sprite = ButtonIcons.Get(action, isKeyboard ? InputDeviceKind.Keyboard : KindlerInput.GamepadKind);
        if (image.sprite == sprite) return;

        image.sprite = sprite;
        image.rectTransform.sizeDelta = sprite.rect.size;
    }
}
