using UnityEngine;

// Menggambar bentuk kecil dari baris huruf: '#' berwarna, dan sekelilingnya diberi garis tepi gelap
// supaya terbaca di depan api maupun di ruangan gelap.
public static class PixelShape
{
    private static readonly Color32 Ink = new Color32(0x12, 0x0E, 0x14, 255);

    // pivot: 0 sampai 1 dari kiri bawah gambarnya.
    public static Sprite Draw(string[] rows, Color32 color, float pixelsPerUnit, Vector2 pivot, bool hasOutline = true)
    {
        int border = hasOutline ? 1 : 0;
        int width = rows[0].Length + border * 2;
        int height = rows.Length + border * 2;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var pixels = new Color32[width * height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (IsFilled(rows, x - border, y - border)) pixels[y * width + x] = color;
                else if (hasOutline && TouchesFilled(rows, x - border, y - border)) pixels[y * width + x] = Ink;
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, width, height), pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
    }

    // Baris pertama adalah yang paling atas.
    private static bool IsFilled(string[] rows, int x, int y)
    {
        int row = rows.Length - 1 - y;
        return row >= 0 && row < rows.Length && x >= 0 && x < rows[row].Length && rows[row][x] == '#';
    }

    private static bool TouchesFilled(string[] rows, int x, int y)
    {
        for (int i = -1; i <= 1; i++)
        {
            for (int j = -1; j <= 1; j++)
            {
                if (IsFilled(rows, x + i, y + j)) return true;
            }
        }

        return false;
    }
}
