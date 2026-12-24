using System.Collections.Generic;
using UnityEngine;

public enum TextLook { Label, Story, Carving, Scratched, Title }

// Menggambar tulisan menjadi sprite untuk ditaruh di dunia, huruf demi huruf dari Resources/huruf.txt.
// Satu piksel huruf tepat satu piksel game, dan setiap tulisan punya garis tepi gelap supaya terbaca di mana pun.
public static class PixelText
{
    private const float PixelsPerUnit = 32f;
    private const int LineHeight = 12;
    private const int SpaceWidth = 4;

    private static readonly Color32 Ink = new Color32(0x12, 0x0E, 0x14, 255);
    private static readonly Color32 LabelColor = new Color32(0xC9, 0xCE, 0xD6, 255);
    private static readonly Color32 StoryColor = new Color32(0xF7, 0xC8, 0x77, 255);
    private static readonly Color32 CarvedColor = new Color32(0x95, 0xA2, 0xB1, 255); // batu: bukan putih bahaya, bukan jingga api
    private static readonly Color32 TitleColor = new Color32(0xFF, 0xF3, 0xC4, 255);

    private static readonly Dictionary<(string, TextLook), Sprite> made = new Dictionary<(string, TextLook), Sprite>();
    private static Dictionary<char, string[]> letters;

    // Titik tumpunya di tengah bawah.
    public static Sprite Get(string text, TextLook look)
    {
        if (made.TryGetValue((text, look), out Sprite sprite) && sprite != null) return sprite;

        sprite = Draw(text, look);
        made[(text, look)] = sprite;
        return sprite;
    }

    public static bool HasLetter(char letter)
    {
        letters ??= ReadLetters();
        return letter == ' ' || letter == '\n' || letters.ContainsKey(letter);
    }

    private static Sprite Draw(string text, TextLook look)
    {
        letters ??= ReadLetters();
        int scale = look == TextLook.Title || look == TextLook.Scratched ? 2 : 1;

        string[] lines = text.Split('\n');
        int width = 0;
        foreach (string line in lines) width = Mathf.Max(width, Measure(line));

        // Lebarnya genap, supaya tengahnya jatuh tepat di antara dua piksel.
        int textureWidth = width * scale + 2 + 2 * scale;
        textureWidth += textureWidth % 2;
        int height = (lines.Length * LineHeight + 1) * scale + 2;

        var dots = new HashSet<Vector2Int>();
        for (int i = 0; i < lines.Length; i++)
        {
            int left = (textureWidth - Measure(lines[i]) * scale) / 2;
            int top = height - 1 - scale - i * LineHeight * scale;
            AddLine(dots, lines[i], left, top, scale, look == TextLook.Scratched);
        }

        var texture = new Texture2D(textureWidth, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var pixels = new Color32[textureWidth * height];

        foreach (Vector2Int dot in dots)
        {
            for (int y = dot.y - 1; y <= dot.y + 1; y++)
            {
                for (int x = dot.x - 1; x <= dot.x + 1; x++)
                {
                    if (x >= 0 && y >= 0 && x < textureWidth && y < height) pixels[y * textureWidth + x] = Ink;
                }
            }
        }

        Color32 color = look == TextLook.Label ? LabelColor : look == TextLook.Story ? StoryColor : look == TextLook.Title ? TitleColor : CarvedColor;
        foreach (Vector2Int dot in dots)
        {
            if (dot.x >= 0 && dot.y >= 0 && dot.x < textureWidth && dot.y < height) pixels[dot.y * textureWidth + dot.x] = color;
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, textureWidth, height), new Vector2(0.5f, 0f), PixelsPerUnit, 0, SpriteMeshType.FullRect);
    }

    private static int Measure(string line)
    {
        int width = 0;
        foreach (char letter in line) width += letter == ' ' ? SpaceWidth : letters[letter][0].Length + 1;
        return width - 1;
    }

    private static void AddLine(HashSet<Vector2Int> dots, string line, int x, int top, int scale, bool isScratched)
    {
        // Goresan tangan: tiap huruf naik turun, dan sebagian garisnya kebablasan ke bawah.
        var random = new System.Random(line.Length);

        foreach (char letter in line)
        {
            if (letter == ' ')
            {
                x += SpaceWidth * scale;
                continue;
            }

            string[] rows = letters[letter];
            int drop = isScratched ? random.Next(0, 4) : 0;

            for (int row = 0; row < rows.Length; row++)
            {
                for (int column = 0; column < rows[row].Length; column++)
                {
                    if (rows[row][column] != '1') continue;

                    bool overshoots = isScratched && row == 6 && random.Next(3) == 0;
                    int length = overshoots ? scale + random.Next(1, 4) : scale;
                    for (int i = 0; i < scale; i++)
                    {
                        for (int j = 0; j < length; j++) dots.Add(new Vector2Int(x + column * scale + i, top - row * scale - j - drop));
                    }
                }
            }

            x += (rows[0].Length + 1) * scale;
        }
    }

    // Tiap baris: hurufnya, lalu baris-baris pikselnya dari atas ke bawah.
    private static Dictionary<char, string[]> ReadLetters()
    {
        var result = new Dictionary<char, string[]>();
        foreach (string line in Resources.Load<TextAsset>("huruf").text.Split('\n'))
        {
            string[] parts = line.Trim().Split(' ');
            if (parts.Length > 1) result[parts[0][0]] = parts[1..];
        }

        return result;
    }
}
