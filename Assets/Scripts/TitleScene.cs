using System;
using UnityEngine;
using UnityEngine.UI;

// Latar layar judul: lapisannya bergeser pelan mengikuti api yang dipilih, dan abu turun dari atas.
public class TitleScene : MonoBehaviour
{
    [Serializable]
    private struct Layer
    {
        public RectTransform image;
        public float depth; // 0 diam di kejauhan, 1 paling dekat
    }

    [SerializeField] private Layer[] layers;
    [SerializeField] private RectTransform flame;
    [SerializeField] private float drift = 14f;
    [SerializeField] private float followTime = 0.6f;

    [Header("Abu")]
    [SerializeField] private RectTransform[] ash;
    [SerializeField] private Vector2 area = new Vector2(680f, 380f);
    [SerializeField] private float fallSpeed = 11f;

    private float side;
    private float sideSpeed;

    private void Awake()
    {
        foreach (RectTransform flake in ash)
        {
            flake.anchoredPosition = new Vector2(UnityEngine.Random.Range(-0.5f, 0.5f) * area.x, UnityEngine.Random.Range(-0.5f, 0.5f) * area.y);
        }
    }

    private void Update()
    {
        float goal = Mathf.Clamp(flame.anchoredPosition.x / (area.x * 0.5f), -1f, 1f);
        side = Mathf.SmoothDamp(side, goal, ref sideSpeed, followTime, Mathf.Infinity, Time.unscaledDeltaTime);
        foreach (Layer layer in layers)
        {
            float x = Mathf.Round(-side * drift * layer.depth);
            layer.image.anchoredPosition = new Vector2(x, layer.image.anchoredPosition.y);
        }

        for (int i = 0; i < ash.Length; i++) Fall(ash[i], i);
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
