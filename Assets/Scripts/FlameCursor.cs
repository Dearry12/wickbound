using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Satu api kecil untuk seluruh menu. Melompat dari sumbu ke sumbu mengikuti pilihan pemain.
public class FlameCursor : MonoBehaviour
{
    [SerializeField] private Image flame;
    [SerializeField] private Image glow;
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float hopTime = 0.13f;
    [SerializeField] private float hopHeight = 16f;

    private const float FrameTime = 0.09f;
    private const float FadeTime = 0.15f;

    private CandleRow current;
    private Vector3 from;
    private float hop = 1f; // 1 berarti sudah hinggap
    private float strength;

    // Ditiup: apinya padam dan tidak menyala lagi. Dipakai saat meninggalkan menu.
    public bool IsBlownOut { get; private set; }

    public void BlowOut() => IsBlownOut = true;

    private void OnDisable()
    {
        current = null;
        strength = 0f;
        IsBlownOut = false;
    }

    // Setelah EventSystem dan semua halaman memilih barisnya.
    private void LateUpdate()
    {
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        CandleRow row = selected != null && selected.activeInHierarchy ? selected.GetComponent<CandleRow>() : null;

        if (row != current && row != null)
        {
            bool isFirst = current == null || strength <= 0f;
            from = flame.transform.position;
            hop = isFirst ? 1f : 0f;
        }

        current = row;
        strength = Mathf.MoveTowards(strength, row != null && !IsBlownOut ? 1f : 0f, Time.unscaledDeltaTime / FadeTime);
        flame.enabled = glow.enabled = strength > 0f;
        if (row != null) Follow(row.WickTip);

        flame.sprite = frames[(int)(Time.unscaledTime / FrameTime) % frames.Length];
        flame.transform.localScale = new Vector3(1f, strength, 1f);
        float flicker = 1f + 0.04f * Mathf.Sin(Time.unscaledTime * 9f) + 0.03f * Mathf.Sin(Time.unscaledTime * 23f);
        glow.color = new Color(1f, 1f, 1f, strength * flicker * 0.9f);
        glow.transform.position = flame.transform.position;
    }

    private void Follow(Vector3 goal)
    {
        hop = Mathf.MoveTowards(hop, 1f, Time.unscaledDeltaTime / hopTime);
        Vector3 place = Vector3.Lerp(from, goal, hop);
        place += transform.up * (Mathf.Sin(hop * Mathf.PI) * hopHeight * transform.lossyScale.y);
        flame.transform.position = hop >= 1f ? goal : place;
    }
}
