using UnityEngine;

// Bar yang memanjang dari kiri. Lebar latar (objek ini) adalah lebar saat penuh.
public class HudBar : MonoBehaviour
{
    [SerializeField] private RectTransform fill;

    // amount: 0 kosong, 1 penuh.
    public void Show(float amount)
    {
        float fullWidth = ((RectTransform)transform).rect.width;

        // Dibulatkan ke piksel utuh. Ke atas, supaya sisa sekecil apa pun tetap terlihat.
        float width = Mathf.Ceil(fullWidth * Mathf.Clamp01(amount));
        fill.sizeDelta = new Vector2(width, fill.sizeDelta.y);
    }
}
