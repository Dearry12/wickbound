using UnityEngine;
using UnityEngine.UI;

// Menampilkan Wick sebagai bar. Warnanya mengikuti keadaan: Blazing, Steady, atau Fading.
public class HudWick : MonoBehaviour
{
    [SerializeField] private KindlerWick target;
    [SerializeField] private HudBar bar;
    [SerializeField] private Image fill;

    [Header("Warna")]
    [SerializeField] private Color blazingColor = new Color32(0xFF, 0xF3, 0xC4, 0xFF);
    [SerializeField] private Color steadyColor = new Color32(0xF5, 0x9A, 0x23, 0xFF);
    [SerializeField] private Color fadingColor = new Color32(0xB5, 0x45, 0x1B, 0xFF);

    private void Update()
    {
        bar.Show(target.Model.Normalized);
        fill.color = StateColor(target.Model.State);
    }

    private Color StateColor(WickState state)
    {
        switch (state)
        {
            case WickState.Blazing: return blazingColor;
            case WickState.Fading: return fadingColor;
            default: return steadyColor;
        }
    }
}
