using UnityEngine;

// Satu kalimat dari menara, dan di bawahnya nama gerakan dengan tombolnya.
// StoryGuide yang memutuskan kapan terlihat.
public class StoryHint : MonoBehaviour
{
    private const float StoryRise = 20f / 32f; // satu baris di atas petunjuk tombolnya

    // Tulisannya abu-abu batu dulu, lalu menghangat seperti ukiran yang tersinari api.
    private static readonly Color ColdTint = new Color(0.55f, 0.65f, 0.85f);

    [SerializeField] private Lesson lesson;
    [SerializeField] private TextId story;
    [SerializeField] private HintLine line; // boleh kosong
    [SerializeField] private Material material;
    [SerializeField] private float fadeTime = 0.4f;

    // Bisa muncul selama Kindler berada di kotak ini.
    [SerializeField] private Vector2 areaCenter;
    [SerializeField] private Vector2 areaSize = new Vector2(8f, 7f);

    [SerializeField] private bool followsPlayer;   // muncul di atas Kindler, bukan di tempat tetap
    [SerializeField] private bool isDuringBossFight;

    // Setengah lebar petunjuk tombol yang paling panjang.
    private const float LineHalfWidth = 3.7f;

    private const float CoverTime = 0.15f;

    private SpriteRenderer storyText;
    private Vector2 place;
    private float storyAlpha;
    private float lineAlpha;
    private float cover = 1f;

    public Lesson Lesson => lesson;
    public bool HasAction => line != null || lesson == Lesson.Rest; // tungku punya petunjuk tombolnya sendiri
    public bool IsDuringBossFight => isDuringBossFight;

    private void Awake()
    {
        storyText = new GameObject("Story").AddComponent<SpriteRenderer>();
        storyText.transform.SetParent(transform, false);
        storyText.transform.localPosition = Vector3.up * StoryRise;
        storyText.sharedMaterial = material;
        storyText.sortingOrder = 30;
        storyText.sprite = PixelText.Get(GameText.Get(story), TextLook.Story);
        storyText.enabled = false;
        place = transform.position;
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
            float halfWidth = Mathf.Max(storyText.sprite.bounds.extents.x, line != null ? LineHalfWidth : 0f);
            transform.position = ScreenEdge.KeepInside(place, halfWidth);
        }

        // Selama menu terbuka petunjuknya minggir, lalu kembali seperti semula.
        cover = Mathf.MoveTowards(cover, KindlerInput.IsBlocked ? 0f : 1f, Time.unscaledDeltaTime / CoverTime);

        Color color = Color.Lerp(ColdTint, Color.white, storyAlpha);
        color.a = storyAlpha * cover;
        storyText.color = color;
        storyText.enabled = story != TextId.None && color.a > 0f;
        if (line != null) line.SetAlpha(lineAlpha * cover);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(areaCenter, areaSize);
    }
}
