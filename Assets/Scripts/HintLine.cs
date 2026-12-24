using UnityEngine;

// Satu baris petunjuk di dunia: gambar tombol, lalu nama gerakannya, rata tengah.
// Gambarnya berganti begitu pemain berpindah alat.
public class HintLine : MonoBehaviour
{
    private const float PixelsPerUnit = 32f;
    private const int IconGap = 2;
    private const int LabelGap = 4;
    private const int LabelRise = -2; // tulisannya sejajar dengan huruf di dalam tombol

    [SerializeField] private GameAction[] actions;
    [SerializeField] private TextId label;
    [SerializeField] private Material material;
    [SerializeField] private int sortingOrder = 30;

    private SpriteRenderer[] icons;
    private SpriteRenderer text;
    private InputDeviceKind shownDevice;
    private TextId shownLabel;
    private float alpha;

    private void Awake()
    {
        icons = new SpriteRenderer[actions.Length];
        for (int i = 0; i < icons.Length; i++) icons[i] = CreatePart("Icon " + (i + 1));
        text = CreatePart("Label");
        Arrange();
        SetAlpha(0f);
    }

    public void SetLabel(TextId newLabel)
    {
        label = newLabel;
    }

    public void SetAlpha(float value)
    {
        alpha = value;
        var color = new Color(1f, 1f, 1f, alpha);
        foreach (SpriteRenderer icon in icons)
        {
            icon.enabled = alpha > 0f;
            icon.color = color;
        }

        text.enabled = alpha > 0f;
        text.color = color;
        if (alpha > 0f && (shownDevice != KindlerInput.Device || shownLabel != label)) Arrange();
    }

    private SpriteRenderer CreatePart(string partName)
    {
        var part = new GameObject(partName).AddComponent<SpriteRenderer>();
        part.transform.SetParent(transform, false);
        part.sharedMaterial = material;
        part.sortingOrder = sortingOrder;
        return part;
    }

    // Semua letak dihitung dalam piksel utuh.
    private void Arrange()
    {
        shownDevice = KindlerInput.Device;
        shownLabel = label;
        text.sprite = PixelText.Get(GameText.Get(label), TextLook.Label);

        float width = text.sprite.rect.width;
        for (int i = 0; i < icons.Length; i++)
        {
            icons[i].sprite = ButtonIcons.Get(actions[i], shownDevice);
            width += icons[i].sprite.rect.width + (i < icons.Length - 1 ? IconGap : LabelGap);
        }

        float x = -Mathf.Floor(width * 0.5f);
        foreach (SpriteRenderer icon in icons)
        {
            icon.transform.localPosition = new Vector3(x / PixelsPerUnit, 0f, 0f); // titik tumpu ikon di kiri bawah
            x += icon.sprite.rect.width + (icon == icons[icons.Length - 1] ? LabelGap : IconGap);
        }

        text.transform.localPosition = new Vector3((x + text.sprite.rect.width * 0.5f) / PixelsPerUnit, LabelRise / PixelsPerUnit, 0f);
    }
}
