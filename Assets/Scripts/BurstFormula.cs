using UnityEngine;

// Rumus Burst dalam gambar: tombol Dash dan bara, tambah tombol Strike, sama dengan IGNITION BURST.
// Bagian yang harus dilakukan sekarang menyala, sisanya redup.
public class BurstFormula : MonoBehaviour
{
    public enum Step { None, Dash, Strike, All }

    [SerializeField] private Material material;
    [SerializeField] private Sprite ember;
    [SerializeField] private float fadeTime = 0.2f;

    private const float PixelsPerUnit = 32f;
    private const int Gap = 5;
    private const float Middle = 0.24f;
    private const float RestingLight = 0.6f;
    private const float DamageDrop = -16f / 32f;

    private SpriteRenderer[] parts; // Dash, bara, tambah, Strike, sama dengan, nama
    private SpriteRenderer damage;
    private InputDeviceKind shownDevice;
    private Step step;
    private float alpha;
    private float width;

    public float HalfWidth => width * 0.5f / PixelsPerUnit * transform.lossyScale.x;

    private void Awake()
    {
        parts = new SpriteRenderer[6];
        for (int i = 0; i < parts.Length; i++) parts[i] = CreatePart("Part " + (i + 1));
        damage = CreatePart("Damage");
        damage.sprite = PixelText.Get(GameText.Get(TextId.BurstDamage), TextLook.Story);
        damage.transform.localPosition = Vector3.up * DamageDrop;
        Arrange();
        Draw();
    }

    // Step.None berarti menghilang.
    public void Show(Step newStep)
    {
        step = newStep;
    }

    private void LateUpdate()
    {
        bool isVisible = step != Step.None && !KindlerInput.IsBlocked;
        alpha = Mathf.MoveTowards(alpha, isVisible ? 1f : 0f, Time.unscaledDeltaTime / fadeTime);
        if (alpha > 0f && shownDevice != KindlerInput.Device) Arrange();
        Draw();
    }

    private void Draw()
    {
        for (int i = 0; i < parts.Length; i++)
        {
            bool isDash = i <= 1;
            bool isStrike = i == 3;
            bool isLit = step == Step.All || (step == Step.Dash && isDash) || (step == Step.Strike && (isStrike || i == 1));
            float light = isLit ? 1f : RestingLight;
            parts[i].enabled = alpha > 0f;
            parts[i].color = new Color(light, light, light, alpha);
        }

        damage.enabled = alpha > 0f;
        damage.color = new Color(1f, 1f, 1f, step == Step.All ? alpha : 0f);
    }

    private SpriteRenderer CreatePart(string partName)
    {
        var part = new GameObject(partName).AddComponent<SpriteRenderer>();
        part.transform.SetParent(transform, false);
        part.sharedMaterial = material;
        part.sortingOrder = 31;
        return part;
    }

    // Berjajar rata tengah. Semua letak dihitung dalam piksel utuh.
    private void Arrange()
    {
        shownDevice = KindlerInput.Device;
        parts[0].sprite = ButtonIcons.Get(GameAction.Dash, shownDevice);
        parts[1].sprite = ember;
        parts[2].sprite = PixelText.Get("+", TextLook.Label);
        parts[3].sprite = ButtonIcons.Get(GameAction.Strike, shownDevice);
        parts[4].sprite = PixelText.Get("=", TextLook.Label);
        parts[5].sprite = PixelText.Get(GameText.Get(TextId.Burst), TextLook.Label);

        width = -Gap;
        foreach (SpriteRenderer part in parts) width += Width(part) + Gap;

        float x = -Mathf.Floor(width * 0.5f);
        foreach (SpriteRenderer part in parts)
        {
            // Titik tumpu tiap gambar berbeda, jadi yang disejajarkan adalah tepi kiri dan tengahnya.
            Bounds bounds = part.sprite.bounds;
            part.transform.localPosition = new Vector3(x / PixelsPerUnit - bounds.min.x, Mathf.Round((Middle - bounds.center.y) * PixelsPerUnit) / PixelsPerUnit, 0f);
            x += Width(part) + Gap;
        }
    }

    private static float Width(SpriteRenderer part) => Mathf.Ceil(part.sprite.bounds.size.x * PixelsPerUnit);
}
