using System.Collections.Generic;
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

    private const int AdviceRise = 29; // di atas nama boss
    private static readonly Color AdviceColor = new Color32(0xF7, 0xC8, 0x77, 255);
    private static readonly Color NotchColor = new Color32(0x12, 0x0E, 0x14, 255);

    private Text advice;
    private readonly List<Image> notches = new List<Image>(); // batas ruas di bar

    private float shown = 1f;
    private float fullLength;

    private void Awake()
    {
        fullLength = fuse.sizeDelta.x;

        // Kalimatnya memakai huruf yang sama dengan nama boss, di atas namanya.
        advice = Instantiate(title, title.transform.parent);
        advice.name = "Advice";
        advice.color = AdviceColor;
        advice.horizontalOverflow = HorizontalWrapMode.Overflow;
        advice.alignment = TextAnchor.MiddleCenter;
        var place = advice.rectTransform;
        place.anchorMin = place.anchorMax = fuse.anchorMin;
        place.pivot = new Vector2(0.5f, 0.5f);
        place.anchoredPosition = fuse.anchoredPosition + new Vector2(fullLength * 0.5f, AdviceRise);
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

        advice.text = GameText.Get(boss.Advice);
        ShowNotches(boss.Segments);
    }

    private void ShowNotches(int segments)
    {
        while (notches.Count < segments - 1)
        {
            var notch = new GameObject("Notch", typeof(Image)).GetComponent<Image>();
            notch.transform.SetParent(fuse.parent, false);
            notch.color = NotchColor;
            notch.raycastTarget = false;
            notch.rectTransform.anchorMin = notch.rectTransform.anchorMax = fuse.anchorMin;
            notch.rectTransform.sizeDelta = new Vector2(2f, 8f);
            notches.Add(notch);
        }

        for (int i = 0; i < notches.Count; i++)
        {
            notches[i].enabled = i < segments - 1;
            if (!notches[i].enabled) continue;
            float along = Mathf.Round(fullLength * (i + 1) / segments);
            notches[i].rectTransform.anchoredPosition = fuse.anchoredPosition + new Vector2(along, 0f);
        }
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
