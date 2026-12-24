using System;
using UnityEngine;

// Yang ditampilkan saat Kindler mendapat kemampuan atau senjata baru.
[Serializable]
public struct PowerIntro
{
    public TextId title;
    public TextId story;
    public Sprite picture;
}

// Momen singkat saat mendapat sesuatu yang baru: dunia melambat dan meredup, bendanya melayang
// lalu terhisap ke tangan Kindler, kilatan, dan namanya muncul. Bisa dilewati dengan tombol apa pun.
public class PowerMoment : MonoBehaviour
{
    [SerializeField] private KindlerHealth player;
    [SerializeField] private KindlerRig rig;
    [SerializeField] private Material material;
    [SerializeField] private HintLine[] lines; // satu untuk setiap PowerIntro yang punya tombol
    [SerializeField] private Sound riseSound;
    [SerializeField] private Sound revealSound;

    [Header("Urutan (detik waktu nyata)")]
    [SerializeField] private float slowScale = 0.3f;
    [SerializeField] private float slowTime = 0.6f;
    [SerializeField] private float skipAfter = 0.4f;
    [SerializeField] private float pullTime = 0.7f;   // bendanya mulai terhisap
    [SerializeField] private float revealTime = 1.05f; // kilatan, lalu namanya
    [SerializeField] private float endTime = 1.8f;     // kendali kembali
    [SerializeField] private float textTime = 3f;      // namanya tinggal selama ini
    [SerializeField] private float nameTime = 1.8f;    // untuk nama tanpa momen

    [Header("Tampilan")]
    [SerializeField] private float floatHeight = 1.8f;
    [SerializeField] private float dimStrength = 0.7f;
    [SerializeField] private Color flashColor = new Color(1f, 0.85f, 0.55f, 0.35f);

    // Tirai gelap: di atas dunia, tetapi di bawah Kindler dan apinya.
    private const int DimOrder = 7;
    private const int ItemOrder = 31;
    private const float FadeTime = 0.3f;

    private SpriteRenderer dim;
    private SpriteRenderer flash;
    private SpriteRenderer item;
    private SpriteRenderer title;
    private SpriteRenderer story;
    private HintLine line;

    private float time;
    private float textTimer;
    private float dimAlpha;
    private float flashAlpha;
    private Vector2 itemStart;
    private Vector2 textPlace;
    private bool isPlaying;
    private bool isPulling;
    private bool isRevealed;
    private EffectSprite sparks; // berputar terus sampai dihentikan

    // Selama ini tidak ada petunjuk lain yang muncul.
    public static bool IsShowing { get; private set; }

    public bool IsPlaying => isPlaying;

    // Bendanya belum sampai di tangan Kindler.
    public static bool IsReceiving { get; private set; }

    private void Awake()
    {
        IsShowing = IsReceiving = false;
        Sprite square = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), Vector2.one * 0.5f, 4f);
        dim = CreatePart("Dim", DimOrder, square);
        flash = CreatePart("Flash", ItemOrder - 1, square);
        dim.transform.localScale = flash.transform.localScale = new Vector3(24f, 14f, 1f); // sedikit lebih besar dari layar
        item = CreatePart("Item", ItemOrder, null);
        title = CreatePart("Title", ItemOrder, null);
        story = CreatePart("Story", ItemOrder, null);
    }

    private void OnDisable()
    {
        End();
        IsShowing = false;
    }

    // from: tempat bendanya muncul. lineIndex: petunjuk tombol yang ikut ditampilkan, -1 kalau tidak ada.
    public void Play(PowerIntro intro, Vector2 from, int lineIndex = -1)
    {
        End();
        time = 0f;
        isPlaying = IsShowing = IsReceiving = true;
        isPulling = isRevealed = false;
        itemStart = from;
        item.sprite = intro.picture;
        PrepareText(intro.title, intro.story, lineIndex);

        KindlerInput.IsWatching = true;
        player.IsProtected = true;
        if (CombatFeel.Instance != null) CombatFeel.Instance.PlayFlash(slowScale, slowTime);
        AudioManager.Play(riseSound);
    }

    // Hanya nama dan kalimatnya, tanpa menghentikan apa pun.
    public void ShowName(TextId newTitle, TextId newStory, float duration = 0f)
    {
        if (isPlaying) return;

        PrepareText(newTitle, newStory, -1);
        textTimer = duration > 0f ? duration : nameTime;
        IsShowing = true;
    }

    private void PrepareText(TextId newTitle, TextId newStory, int lineIndex)
    {
        foreach (HintLine other in lines) other.SetAlpha(0f);
        line = lineIndex >= 0 ? lines[lineIndex] : null;
        title.sprite = PixelText.Get(GameText.Get(newTitle), TextLook.Title);
        story.sprite = PixelText.Get(GameText.Get(newStory), TextLook.Story);
        textTimer = 0f;

        textPlace = player.transform.position;
    }

    // Diatur setiap frame: kamera bisa masih bergerak saat namanya muncul.
    private void PlaceText()
    {
        float halfWidth = Mathf.Max(title.sprite.bounds.extents.x, story.sprite.bounds.extents.x);
        Vector2 center = ScreenEdge.KeepInside(textPlace, halfWidth);
        Place(title.transform, center + Vector2.up * 4.2f);
        Place(story.transform, center + Vector2.up * 3.6f);
        if (line != null) Place(line.transform, center + Vector2.up * 2.9f);
    }

    private static void Place(Transform part, Vector2 position)
    {
        part.position = new Vector3(Mathf.Round(position.x * 32f) / 32f, Mathf.Round(position.y * 32f) / 32f, 0f);
    }

    private void LateUpdate()
    {
        if (KindlerInput.IsPaused) return;

        // Satu frame yang tersendat tidak boleh menelan seluruh momennya.
        float step = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        if (isPlaying) Advance(step);

        dimAlpha = Mathf.MoveTowards(dimAlpha, isPlaying ? dimStrength : 0f, step / FadeTime);
        flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, step * 4f);
        ShowScreen(dim, new Color(0f, 0f, 0f, dimAlpha));
        ShowScreen(flash, new Color(flashColor.r, flashColor.g, flashColor.b, flashAlpha));

        textTimer -= step;
        ShowText(Mathf.Clamp01(textTimer / FadeTime));
        IsShowing = isPlaying || textTimer > 0f;
    }

    private void Advance(float step)
    {
        time += step;
        if (time >= skipAfter && KindlerInput.AnyPressed && !isRevealed)
        {
            time = endTime; // langsung ke namanya
        }

        MoveItem();

        if (!isPulling && time >= pullTime && time < revealTime)
        {
            isPulling = true;
            sparks = EffectPlayer.Play("charge", rig.HandPosition);
        }

        if (!isRevealed && time >= revealTime) Reveal();
        if (time >= endTime) End();
    }

    private void MoveItem()
    {
        item.enabled = time < revealTime;

        // Naik cepat lalu melambat, menyala, kemudian terhisap semakin cepat.
        float rise = Mathf.Clamp01(time / pullTime);
        float pull = Mathf.InverseLerp(pullTime, revealTime, time);
        Vector2 top = itemStart + Vector2.up * floatHeight;
        Vector2 floating = Vector2.Lerp(itemStart, top, 1f - (1f - rise) * (1f - rise));
        Place(item.transform, Vector2.Lerp(floating, rig.HandPosition, pull * pull));
        item.color = Color.Lerp(new Color(0.25f, 0.25f, 0.3f), Color.white, rise);
    }

    private void Reveal()
    {
        isRevealed = true;
        IsReceiving = false;
        StopSparks();
        flashAlpha = GameSave.Data.reduceFlashes ? 0f : flashColor.a;
        textTimer = textTime;
        AudioManager.Play(revealSound);
    }

    private void End()
    {
        if (!isPlaying) return;

        isPlaying = IsReceiving = false;
        StopSparks();
        item.enabled = false;
        player.IsProtected = false;
        KindlerInput.IsWatching = false;
    }

    private void StopSparks()
    {
        if (sparks != null) sparks.Stop();
        sparks = null;
    }

    // Selalu tepat di depan kamera.
    private static void ShowScreen(SpriteRenderer screen, Color color)
    {
        Vector3 camera = Camera.main.transform.position;
        screen.transform.position = new Vector3(camera.x, camera.y, 0f);
        screen.color = color;
        screen.enabled = color.a > 0f;
    }

    private void ShowText(float alpha)
    {
        var color = new Color(1f, 1f, 1f, alpha);
        title.color = story.color = color;
        title.enabled = story.enabled = alpha > 0f;
        if (alpha > 0f) PlaceText();
        if (line != null) line.SetAlpha(GameSave.Data.hints ? alpha : 0f);
    }

    private SpriteRenderer CreatePart(string partName, int order, Sprite sprite)
    {
        var part = new GameObject(partName).AddComponent<SpriteRenderer>();
        part.transform.SetParent(transform, false);
        part.sharedMaterial = material;
        part.sortingOrder = order;
        part.sprite = sprite;
        part.enabled = false;
        return part;
    }
}
