using System;
using UnityEngine;
using UnityEngine.UI;

// Latar layar judul. Lapisannya bergeser sangat pelan, apinya berkedip, lilin menetes, dan abu turun.
public class TitleScene : MonoBehaviour
{
    [Serializable]
    private struct Layer
    {
        public RectTransform image;
        public float depth; // 0 diam di kejauhan, 1 paling dekat
    }

    [Header("Lapisan")]
    [SerializeField] private Layer[] layers;
    [SerializeField] private float drift = 5f;
    [SerializeField] private float driftTime = 24f; // detik untuk satu ayunan bolak-balik

    [Header("Api di kepala Kindler dan di huruf I")]
    [SerializeField] private Image[] flames;
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float frameTime = 0.09f;
    [SerializeField] private Image glow;

    [Header("Tetesan lilin")]
    [SerializeField] private RectTransform[] drops;
    [SerializeField] private float dropEvery = 3.2f;
    [SerializeField] private float dropGravity = 160f;
    [SerializeField] private float dropLength = 70f; // hilang setelah jatuh sejauh ini

    [Header("Abu")]
    [SerializeField] private RectTransform[] ash;
    [SerializeField] private Vector2 area = new Vector2(680f, 420f);
    [SerializeField] private float fallSpeed = 11f;

    private const float HalfUnit = 2f; // gambarnya dua piksel per satuan, jadi langkah terkecilnya setengah

    private float[] layerX;
    private Vector2[] dropStart;

    private void Awake()
    {
        layerX = new float[layers.Length];
        for (int i = 0; i < layers.Length; i++) layerX[i] = layers[i].image.anchoredPosition.x;

        dropStart = new Vector2[drops.Length];
        for (int i = 0; i < drops.Length; i++) dropStart[i] = drops[i].anchoredPosition;

        foreach (RectTransform flake in ash)
        {
            flake.anchoredPosition = new Vector2(UnityEngine.Random.Range(-0.5f, 0.5f) * area.x, UnityEngine.Random.Range(-0.5f, 0.5f) * area.y);
        }
    }

    private void Update()
    {
        float time = Time.unscaledTime;
        float side = GameSave.Data.reduceFlashes ? 0f : Mathf.Sin(time / driftTime * Mathf.PI * 2f);
        for (int i = 0; i < layers.Length; i++)
        {
            RectTransform image = layers[i].image;
            float x = layerX[i] + Mathf.Round(side * drift * layers[i].depth * HalfUnit) / HalfUnit;
            image.anchoredPosition = new Vector2(x, image.anchoredPosition.y);
        }

        for (int i = 0; i < flames.Length; i++) flames[i].sprite = frames[(int)(time / frameTime + i * 3) % frames.Length];
        float flicker = 0.85f + 0.06f * Mathf.Sin(time * 9f) + 0.05f * Mathf.Sin(time * 23f);
        glow.color = new Color(1f, 1f, 1f, flicker);

        for (int i = 0; i < drops.Length; i++) Drip(i, time);
        for (int i = 0; i < ash.Length; i++) Fall(ash[i], i);
    }

    // Menggantung sambil membesar, lalu jatuh. Tiap tetes punya giliran sendiri.
    private void Drip(int index, float time)
    {
        const float SwellTime = 1.2f;
        float cycle = Mathf.Repeat(time + index * 1.7f, dropEvery + index * 0.9f);
        float falling = Mathf.Max(0f, cycle - SwellTime);
        float distance = 0.5f * dropGravity * falling * falling;

        drops[index].gameObject.SetActive(distance < dropLength);
        drops[index].anchoredPosition = dropStart[index] + Vector2.down * Mathf.Round(distance);
        drops[index].localScale = Vector3.one * Mathf.Clamp01(cycle / SwellTime);
    }

    private void Fall(RectTransform flake, int index)
    {
        // Setiap abu punya kecepatan dan ayunan sendiri.
        float speed = fallSpeed * (0.6f + index % 5 * 0.2f);
        Vector2 place = flake.anchoredPosition;
        place.y -= speed * Time.unscaledDeltaTime;
        place.x += Mathf.Sin(Time.unscaledTime * 0.7f + index) * 5f * Time.unscaledDeltaTime;
        if (place.y < -area.y * 0.5f) place = new Vector2(UnityEngine.Random.Range(-0.5f, 0.5f) * area.x, area.y * 0.5f);
        flake.anchoredPosition = place;
    }
}
