using System.Collections.Generic;
using UnityEngine;

// Kata pendek yang melayang di tempat kejadian: BURST, BURST x2, atau NEEDS A BURST kalau tebasan biasa memantul.
// Dipasang sendiri oleh BurstMarks.
public class BurstWords : MonoBehaviour
{
    private const float ShowTime = 0.75f;
    private const float RiseSpeed = 1.4f;
    private const float BlockedGap = 1.2f; // jangan mengulang nasihat di setiap pukulan
    private static readonly Color CoolColor = new Color(0.62f, 0.74f, 0.95f);

    private class Word
    {
        public SpriteRenderer picture;
        public Vector2 place;
        public Color color;
        public float left;
    }

    private readonly List<Word> words = new List<Word>();
    private KindlerStrike strike;
    private Ignition ignition;
    private Material material;
    private float nextBlockedTime;

    public string LastWord { get; private set; } = "";

    public void Setup(KindlerStrike player, Material newMaterial)
    {
        strike = player;
        ignition = player.GetComponent<Ignition>();
        material = newMaterial;
        ignition.Exploded += OnExploded;
        strike.Blocked += OnBlocked;
    }

    private void OnDestroy()
    {
        if (ignition == null) return;
        ignition.Exploded -= OnExploded;
        strike.Blocked -= OnBlocked;
    }

    private void OnExploded(Vector2 position, bool isHot)
    {
        int count = ignition.Streak.Count;
        string name = GameText.Get(TextId.BurstShort);
        Say(count > 1 ? $"{name} x{count}" : name, TextLook.Title, position + Vector2.up * 1.1f, Color.white);
    }

    // Pukulan memantul berarti sasarannya butuh Burst. Heavy Strike yang memantul juga.
    private void OnBlocked(Vector2 position)
    {
        if (Time.time < nextBlockedTime) return;

        nextBlockedTime = Time.time + BlockedGap;
        Say(GameText.Get(TextId.NeedsBurst), TextLook.Label, position + Vector2.up * 1.3f, CoolColor);
    }

    private void Say(string text, TextLook look, Vector2 place, Color color)
    {
        LastWord = text;
        Word word = Take();
        word.picture.sprite = PixelText.Get(text, look);
        word.place = ScreenEdge.KeepInside(place, word.picture.sprite.bounds.extents.x);
        word.color = color;
        word.left = ShowTime;
        Draw(word);
    }

    private Word Take()
    {
        foreach (Word word in words)
        {
            if (word.left <= 0f) return word;
        }

        var part = new GameObject("Burst Word").AddComponent<SpriteRenderer>();
        part.transform.SetParent(transform, false);
        part.sharedMaterial = material;
        part.sortingOrder = 32;
        var created = new Word { picture = part };
        words.Add(created);
        return created;
    }

    private void LateUpdate()
    {
        foreach (Word word in words)
        {
            if (word.left <= 0f) continue;

            word.left -= Time.deltaTime;
            word.place += Vector2.up * (RiseSpeed * word.left * Time.deltaTime); // naik cepat, lalu melambat
            Draw(word);
        }
    }

    private static void Draw(Word word)
    {
        Color color = word.color;
        color.a = Mathf.Clamp01(word.left / 0.2f);
        word.picture.enabled = word.left > 0f;
        word.picture.color = color;
        word.picture.transform.position = PixelArt.Snap(word.place, PixelArt.World);
    }
}
