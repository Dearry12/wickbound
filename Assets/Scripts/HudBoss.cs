using UnityEngine;
using UnityEngine.UI;

// Sisa kekuatan boss sebagai sumbu yang terbakar habis. Hanya terlihat selama pertarungan.
public class HudBoss : MonoBehaviour
{
    [SerializeField] private Enemy[] bosses; // semuanya IBoss, tidak pernah bertarung bersamaan
    [SerializeField] private Text title;
    [SerializeField] private RectTransform fuse;  // bagian yang belum terbakar, titik tumpunya di kiri
    [SerializeField] private Image flame;
    [SerializeField] private Sprite[] frames;

    // Anak dari objek ini. Script ini harus tetap aktif supaya bisa memunculkannya lagi.
    [SerializeField] private GameObject panel;

    private const float FrameTime = 0.08f;
    private const float BurnSpeed = 1.2f; // sumbunya menyusul perlahan, supaya setiap pukulan terlihat

    private float shown = 1f;
    private float fullLength;

    private void Awake()
    {
        fullLength = fuse.sizeDelta.x;
    }

    private void Update()
    {
        IBoss boss = FindFighting();
        panel.SetActive(boss != null);
        if (boss == null)
        {
            shown = 1f;
            return;
        }

        title.text = GameText.Get(boss.Title);
        shown = Mathf.MoveTowards(shown, boss.Remaining, BurnSpeed * Time.deltaTime);
        float length = Mathf.Ceil(fullLength * shown);
        fuse.sizeDelta = new Vector2(length, fuse.sizeDelta.y);
        flame.rectTransform.anchoredPosition = new Vector2(length, flame.rectTransform.anchoredPosition.y);
        flame.sprite = frames[(int)(Time.time / FrameTime) % frames.Length];
    }

    private IBoss FindFighting()
    {
        foreach (Enemy enemy in bosses)
        {
            if (enemy is IBoss boss && boss.IsFighting) return boss;
        }

        return null;
    }
}
