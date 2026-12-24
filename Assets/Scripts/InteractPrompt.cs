using UnityEngine;

// Petunjuk tombol di dunia, di atas Rest Brazier. Ikonnya mengikuti alat yang terakhir dipakai.
public class InteractPrompt : MonoBehaviour
{
    [SerializeField] private SpriteRenderer icon;
    [SerializeField] private SpriteRenderer label;

    [Header("Ikon")]
    [SerializeField] private Sprite keyboardIcon;
    [SerializeField] private Sprite gamepadIcon;

    [Header("Tulisan")]
    [SerializeField] private Sprite lightText;
    [SerializeField] private Sprite restText;

    public void Show(bool visible, bool isLit)
    {
        icon.enabled = visible;
        label.enabled = visible;
        icon.sprite = KindlerInput.UsingGamepad ? gamepadIcon : keyboardIcon;
        label.sprite = isLit ? restText : lightText;
    }
}
