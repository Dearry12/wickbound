using UnityEngine;

// Dua ukuran piksel di game ini. Dunia digambar 32 piksel per unit, karakter dan efeknya 64,
// jadi karakter terlihat lebih halus daripada tempatnya berdiri.
public static class PixelArt
{
    public const float World = 32f;
    public const float Detail = 64f;

    // Menempelkan titik ke kotak piksel, supaya gambar tidak bergetar saat bergerak.
    public static Vector2 Snap(Vector2 point, float pixelsPerUnit = Detail)
    {
        return new Vector2(Mathf.Round(point.x * pixelsPerUnit), Mathf.Round(point.y * pixelsPerUnit)) / pixelsPerUnit;
    }
}
