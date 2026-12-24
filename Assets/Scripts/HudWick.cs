using UnityEngine;
using UnityEngine.UI;

// Wick sebagai lilin yang meleleh. Tingginya sisa Wick, dan apinya mengikuti keadaannya:
// besar saat Blazing, sedang saat Steady, kecil saat Fading.
public class HudWick : MonoBehaviour
{
    [SerializeField] private KindlerWick target;
    [SerializeField] private RectTransform body; // titik tumpunya di bawah
    [SerializeField] private Image wax;
    [SerializeField] private Image flame;
    [SerializeField] private Image glow;

    [Header("Tinggi lilin")]
    [SerializeField] private float shortest = 7f;
    [SerializeField] private float tallest = 38f;

    [Header("Api")]
    [SerializeField] private Sprite[] blazing;
    [SerializeField] private Sprite[] steady;
    [SerializeField] private Sprite[] fading;
    [SerializeField] private Color fadingWax = new Color(0.72f, 0.55f, 0.5f);

    private const float FrameTime = 0.09f;
    private const float ShakeTime = 0.3f;

    private Vector2 restPosition;
    private float shakeTimer;

    private void Awake()
    {
        restPosition = ((RectTransform)transform).anchoredPosition;
    }

    // Wick kurang: lilinnya bergetar dan apinya berkedip.
    public void Refuse() => shakeTimer = ShakeTime;

    private void Update()
    {
        WickModel wick = target.Model;
        float height = Mathf.Round(Mathf.Lerp(shortest, tallest, wick.Normalized));
        body.sizeDelta = new Vector2(body.sizeDelta.x, height);

        bool isFading = wick.State == WickState.Fading;
        wax.color = isFading ? fadingWax : Color.white;

        Sprite[] frames = isFading ? fading : wick.State == WickState.Blazing ? blazing : steady;
        flame.sprite = frames[(int)(Time.time / FrameTime) % frames.Length];
        flame.rectTransform.sizeDelta = flame.sprite.rect.size * 0.5f;
        flame.rectTransform.anchoredPosition = new Vector2(0f, height + 3f);
        glow.rectTransform.anchoredPosition = new Vector2(0f, height + 10f);
        glow.color = new Color(1f, 1f, 1f, isFading ? 0.25f : 0.35f + 0.35f * wick.Normalized);

        shakeTimer -= Time.deltaTime;
        bool isShaking = shakeTimer > 0f;
        float offset = isShaking ? Mathf.Sign(Mathf.Sin(shakeTimer * 80f)) : 0f;
        ((RectTransform)transform).anchoredPosition = restPosition + Vector2.right * offset;
        flame.enabled = wick.Value > 0f && !(isShaking && Mathf.Repeat(shakeTimer, 0.1f) < 0.05f);
    }
}
