using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Satu pilihan menu: bilah gelap yang menempel di tepi kiri layar.
// Yang terpilih memanjang, memekat, dan teksnya paling terang. Api di ujungnya digambar FlameCursor.
// Mouse memilih bilah yang sama dengan keyboard dan controller.
[RequireComponent(typeof(Selectable))]
public class MenuRow : MonoBehaviour, IPointerEnterHandler
{
    [SerializeField] private Image bar;  // titik tumpunya di kiri, jadi memanjang ke kanan
    [SerializeField] private Text label;
    [SerializeField] private Text value; // boleh kosong. Di Settings: ON, OFF, atau persen
    [SerializeField] private float restWidth = 190f;
    [SerializeField] private float selectedWidth = 262f;
    [SerializeField] private float flameX = 22f; // letak api, dihitung dari ujung kiri bilah

    private static readonly Color RestBar = new Color(0.03f, 0.045f, 0.07f, 0.72f);
    private static readonly Color SelectedBar = new Color(0.02f, 0.03f, 0.05f, 0.97f);
    private static readonly Color RestText = new Color32(0xA9, 0xB4, 0xC0, 0xFF);
    private static readonly Color SelectedText = new Color32(0xFF, 0xF3, 0xC4, 0xFF);
    private static readonly Color DisabledText = new Color32(0x56, 0x60, 0x6C, 0xFF);

    private const float GrowTime = 0.12f;

    private Selectable item;
    private float growth; // 0 biasa, 1 terpilih

    public Selectable Item => item != null ? item : item = GetComponent<Selectable>();
    public Text Label => label;
    public Text Value => value;

    // Tempat api berdiri, sedikit di atas dasar bilahnya.
    public Vector3 FlamePoint => bar.transform.TransformPoint(new Vector3(flameX, bar.rectTransform.rect.yMin + 3f, 0f));

    private bool IsSelected => EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;

    private void Awake()
    {
        if (Item is Button button) button.onClick.AddListener(MenuSounds.Choose);
    }

    private void OnEnable()
    {
        growth = 0f;
        Show();
    }

    private void Update()
    {
        growth = Mathf.MoveTowards(growth, IsSelected ? 1f : 0f, Time.unscaledDeltaTime / GrowTime);
        Show();
    }

    private void Show()
    {
        float eased = 1f - (1f - growth) * (1f - growth); // cepat di awal, lembut di akhir
        bar.rectTransform.sizeDelta = new Vector2(Mathf.Round(Mathf.Lerp(restWidth, selectedWidth, eased)), bar.rectTransform.sizeDelta.y);
        bar.color = Color.Lerp(RestBar, SelectedBar, growth);

        Color text = Item.IsInteractable() ? Color.Lerp(RestText, SelectedText, growth) : DisabledText;
        label.color = text;
        if (value != null) value.color = text;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (Item.IsInteractable()) Item.Select();
    }
}
