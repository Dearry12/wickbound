using UnityEngine;
using UnityEngine.UI;

// Senjata yang dipegang, dan yang akan datang kalau Pass the Flame ditekan.
// Baru terlihat setelah punya dua senjata, karena sebelumnya tidak ada yang bisa diganti.
public class HudWeapon : MonoBehaviour
{
    [SerializeField] private KindlerWeapons target;
    [SerializeField] private KindlerPass pass;
    [SerializeField] private GameObject panel;
    [SerializeField] private RectTransform slot;
    [SerializeField] private Image current;
    [SerializeField] private Image next;

    // Tempat apinya tersisa: menyala kalau senjata yang ditinggalkan akan tetap terbakar.
    [SerializeField] private Image slotFrame;
    [SerializeField] private Sprite readyFrame;
    [SerializeField] private Sprite restFrame;

    private const float PopTime = 0.15f;

    private WeaponData shown;
    private float popTimer;

    private void Update()
    {
        bool isUseful = target.Owned.Count > 1;
        panel.SetActive(isUseful);
        if (!isUseful) return;

        slotFrame.sprite = pass.LeavesFlame ? readyFrame : restFrame;
        next.sprite = target.Next.picture;
        Fit(next, 13f);

        if (shown != target.Current)
        {
            shown = target.Current;
            current.sprite = shown.picture;
            Fit(current, 24f);
            popTimer = PopTime;
        }

        popTimer = Mathf.Max(0f, popTimer - Time.unscaledDeltaTime);
        slot.localScale = Vector3.one * (1f + 0.2f * popTimer / PopTime);
    }

    // Panjangnya dibatasi, supaya Long Match pun muat.
    private static void Fit(Image image, float longest)
    {
        Vector2 size = image.sprite.rect.size * 0.5f;
        float scale = Mathf.Min(1f, longest / Mathf.Max(size.x, size.y));
        image.rectTransform.sizeDelta = size * scale;
    }
}
