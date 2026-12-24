using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Satu pilihan menu berupa lilin. Yang terpilih menyala dan menghangat; apinya sendiri digambar FlameCursor.
// Mouse memilih lilin yang sama dengan keyboard dan controller.
[RequireComponent(typeof(Selectable))]
public class CandleRow : MonoBehaviour, IPointerEnterHandler
{
    [SerializeField] private RectTransform body; // titik tumpunya di bawah, jadi memanjang ke atas
    [SerializeField] private Image warm;         // gambar lilin yang sama, tetapi menyala
    [SerializeField] private Text label;
    [SerializeField] private Color coldText = new Color32(0x95, 0xA2, 0xB1, 0xFF);
    [SerializeField] private Color warmText = new Color32(0xFF, 0xF3, 0xC4, 0xFF);

    private const float WarmTime = 0.12f;
    private const float WickLength = 4f;

    private Selectable item;
    private float warmth;

    public Selectable Item => item != null ? item : item = GetComponent<Selectable>();
    public Text Label => label;

    // Ujung sumbunya, tempat api hinggap.
    public Vector3 WickTip => body.TransformPoint(new Vector3(0f, body.rect.yMax + WickLength, 0f));

    private bool IsSelected => EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;

    private void OnEnable()
    {
        warmth = IsSelected ? 1f : 0f;
        ShowWarmth();
    }

    private void Update()
    {
        warmth = Mathf.MoveTowards(warmth, IsSelected ? 1f : 0f, Time.unscaledDeltaTime / WarmTime);
        ShowWarmth();
    }

    private void ShowWarmth()
    {
        warm.color = new Color(1f, 1f, 1f, warmth);
        label.color = Color.Lerp(coldText, warmText, warmth);
    }

    public void SetHeight(float height)
    {
        body.sizeDelta = new Vector2(body.sizeDelta.x, Mathf.Round(height));
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (Item.IsInteractable()) Item.Select();
    }
}
