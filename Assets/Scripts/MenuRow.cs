using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Dipasang di setiap baris menu. Yang terpilih diberi tanda api kecil,
// dan mouse memilih baris yang sama dengan keyboard.
[RequireComponent(typeof(Selectable))]
public class MenuRow : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
{
    [SerializeField] private Image marker;
    [SerializeField] private Text label;
    [SerializeField] private float markerGap = 10f;

    private Selectable item;

    private void Awake()
    {
        item = GetComponent<Selectable>();
    }

    // Tanda api selalu tepat di kiri teks, juga saat teksnya berganti.
    private void LateUpdate()
    {
        Vector2 position = marker.rectTransform.anchoredPosition;
        position.x = -Mathf.Round(label.preferredWidth * 0.5f + markerGap);
        marker.rectTransform.anchoredPosition = position;
    }

    private void OnDisable()
    {
        marker.enabled = false;
    }

    public void OnSelect(BaseEventData eventData)
    {
        marker.enabled = true;
    }

    public void OnDeselect(BaseEventData eventData)
    {
        marker.enabled = false;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (item.IsInteractable()) item.Select();
    }
}
