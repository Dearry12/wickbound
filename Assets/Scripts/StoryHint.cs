using UnityEngine;

// Satu kalimat dari menara, dan di bawahnya nama gerakan dengan tombolnya.
// StoryGuide yang memutuskan kapan terlihat.
public class StoryHint : MonoBehaviour
{
    private const float StoryRise = 20f / 32f; // satu baris di atas petunjuk tombolnya
    private const float HowDrop = -18f / 32f;  // satu baris di bawahnya

    // Tulisannya abu-abu batu dulu, lalu menghangat seperti ukiran yang tersinari api.
    private static readonly Color ColdTint = new Color(0.55f, 0.65f, 0.85f);

    [SerializeField] private Lesson lesson;
    [SerializeField] private TextId story;
    [SerializeField] private HintLine line; // boleh kosong
    [SerializeField] private TextId how;    // satu kalimat fungsinya, boleh kosong
    [SerializeField] private Echo echo;     // peragaannya, boleh kosong
    [SerializeField] private Material material;
    [SerializeField] private float fadeTime = 0.4f;

    // Bisa muncul selama Kindler berada di kotak ini.
    [SerializeField] private Vector2 areaCenter;
    [SerializeField] private Vector2 areaSize = new Vector2(8f, 7f);

    [Header("Echo mengulang lebih pelan kalau pemain kesulitan")]
    [SerializeField] private float failBelow = -999f; // jatuh lebih rendah dari ini dihitung gagal
    [SerializeField] private int slowAfterFails = 3;
    [SerializeField] private float slowAfterSeconds = 10f;
    [SerializeField] private float slowSpeed = 0.5f;

    [SerializeField] private bool followsPlayer;   // muncul di atas Kindler, bukan di tempat tetap
    [SerializeField] private bool isDuringBossFight;

    // Setengah lebar petunjuk tombol yang paling panjang.
    private const float LineHalfWidth = 3.7f;

    private const float CoverTime = 0.15f;

    // Diatur oleh StoryGuide: tulisannya menyingkir selama Kindler memegang tali, supaya pelita dan talinya terlihat.
    public bool IsAside { get; set; }

    private SpriteRenderer storyText;
    private SpriteRenderer howText;
    private float practiceTime;
    private int fails;
    private bool isBelow;
    private Vector2 place;
    private float storyAlpha;
    private float lineAlpha;
    private float cover = 1f;

    public Lesson Lesson => lesson;
    public bool HasAction => line != null || lesson == Lesson.Rest; // tungku punya petunjuk tombolnya sendiri
    public bool IsDuringBossFight => isDuringBossFight;

    private void Awake()
    {
        storyText = CreateText("Story", story, TextLook.Story, StoryRise);
        howText = CreateText("How", how, TextLook.Label, HowDrop);
        place = transform.position;
    }

    private SpriteRenderer CreateText(string partName, TextId text, TextLook look, float height)
    {
        var part = new GameObject(partName).AddComponent<SpriteRenderer>();
        part.transform.SetParent(transform, false);
        part.transform.localPosition = Vector3.up * height;
        part.sharedMaterial = material;
        part.sortingOrder = 30;
        part.sprite = PixelText.Get(GameText.Get(text), look);
        part.enabled = false;
        return part;
    }

    // Dipanggil selama petunjuk ini tampil dan gerakannya belum berhasil.
    public void Practice(Vector2 player)
    {
        practiceTime += Time.deltaTime;
        bool isLow = player.y < failBelow;
        if (isLow && !isBelow) fails++;
        isBelow = isLow;
        if (echo != null) echo.Speed = fails >= slowAfterFails || practiceTime >= slowAfterSeconds ? slowSpeed : 1f;
    }

    public bool Contains(Vector2 position)
    {
        Vector2 offset = position - areaCenter;
        return Mathf.Abs(offset.x) <= areaSize.x * 0.5f && Mathf.Abs(offset.y) <= areaSize.y * 0.5f;
    }

    public void Place(Vector2 abovePlayer)
    {
        if (followsPlayer) place = abovePlayer;
    }

    public void Hide()
    {
        storyAlpha = lineAlpha = 0f;
    }

    public void Show(bool showsStory, bool showsLine)
    {
        float step = Time.deltaTime / fadeTime;
        storyAlpha = Mathf.MoveTowards(storyAlpha, showsStory ? 1f : 0f, step);
        lineAlpha = Mathf.MoveTowards(lineAlpha, showsLine ? 1f : 0f, step);

        if (storyAlpha > 0f || lineAlpha > 0f)
        {
            float halfWidth = Mathf.Max(storyText.sprite.bounds.extents.x, howText.sprite.bounds.extents.x, line != null ? LineHalfWidth : 0f);
            transform.position = ScreenEdge.KeepInside(place, halfWidth);
        }

        // Selama menu terbuka atau talinya dipegang, petunjuknya minggir, lalu kembali seperti semula.
        cover = Mathf.MoveTowards(cover, KindlerInput.IsBlocked || IsAside ? 0f : 1f, Time.unscaledDeltaTime / CoverTime);

        Color color = Color.Lerp(ColdTint, Color.white, storyAlpha);
        color.a = storyAlpha * cover;
        storyText.color = color;
        storyText.enabled = story != TextId.None && color.a > 0f;
        howText.color = new Color(1f, 1f, 1f, lineAlpha * cover);
        howText.enabled = how != TextId.None && howText.color.a > 0f;
        if (echo != null) echo.IsShown = showsLine;
        if (line != null) line.SetAlpha(lineAlpha * cover, echo);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(areaCenter, areaSize);
    }
}
