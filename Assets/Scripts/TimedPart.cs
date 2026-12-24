using UnityEngine;

// Satu gambar di dalam adegan: kapan muncul, kapan bergerak, kapan hilang.
// Tidak punya jam sendiri. Intro dan StoryMoment yang memberi tahu waktunya, jadi semua gambar selalu serempak.
[RequireComponent(typeof(SpriteRenderer))]
public class TimedPart : MonoBehaviour
{
    private enum Pace { Even, Gentle, Falling } // tetap, pelan di awal dan akhir, semakin cepat

    [Header("Gerak")]
    [SerializeField] private Vector2 travel;
    [SerializeField] private float moveStart;
    [SerializeField] private float moveTime = 1f;
    [SerializeField] private Pace pace = Pace.Gentle;

    [Header("Tampil (0 detik: langsung)")]
    [SerializeField] private float appearAt;
    [SerializeField] private float appearTime;
    [SerializeField] private float vanishAt = 999f;
    [SerializeField] private float vanishTime = 0.5f;

    [Header("Gambar bergerak, boleh kosong")]
    [SerializeField] private Sprite[] frames = new Sprite[0];
    [SerializeField] private float frameTime = 0.09f;

    private const float PixelsPerUnit = 64f;
    private const float FallPower = 1.6f;

    private SpriteRenderer sprite;
    private Vector2 start;
    private Color color;
    private bool isReady;

    // time: detik sejak adegannya dimulai.
    public void Show(float time)
    {
        Prepare();

        Vector2 place = start + travel * Along((time - moveStart) / moveTime);
        transform.localPosition = new Vector3(Round(place.x), Round(place.y), transform.localPosition.z);

        float shown = Fade(time - appearAt, appearTime) * (1f - Fade(time - vanishAt, vanishTime));
        sprite.color = new Color(color.r, color.g, color.b, color.a * shown);
        sprite.enabled = shown > 0f;

        if (frames.Length > 0) sprite.sprite = frames[(int)(Mathf.Max(0f, time) / frameTime) % frames.Length];
    }

    // Letak dan warna di scene adalah keadaan awalnya.
    private void Prepare()
    {
        if (isReady) return;

        isReady = true;
        sprite = GetComponent<SpriteRenderer>();
        start = transform.localPosition;
        color = sprite.color;
    }

    private float Along(float part)
    {
        part = Mathf.Clamp01(part);
        if (pace == Pace.Falling) return Mathf.Pow(part, FallPower);
        return pace == Pace.Gentle ? Mathf.SmoothStep(0f, 1f, part) : part;
    }

    private static float Fade(float passed, float duration)
    {
        if (duration <= 0f) return passed >= 0f ? 1f : 0f;
        return Mathf.Clamp01(passed / duration);
    }

    private static float Round(float value) => Mathf.Round(value * PixelsPerUnit) / PixelsPerUnit;
}
