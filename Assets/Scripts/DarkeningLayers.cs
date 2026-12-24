using System;
using UnityEngine;

// Latar The Long Dark: padam lapis demi lapis, dari yang paling jauh, seiring kegelapan naik.
public class DarkeningLayers : MonoBehaviour
{
    [Serializable]
    private struct Layer
    {
        public SpriteRenderer[] sprites;
        [Range(0f, 1f)] public float from; // kemajuan pendakian saat mulai padam
        [Range(0f, 1f)] public float to;
    }

    [SerializeField] private RisingDark dark;
    [SerializeField] private Layer[] layers;
    [SerializeField] private float darkest = 0.12f;

    private Color[][] colors;

    private void Awake()
    {
        colors = new Color[layers.Length][];
        for (int i = 0; i < layers.Length; i++) colors[i] = Array.ConvertAll(layers[i].sprites, sprite => sprite.color);
    }

    private void Update()
    {
        for (int i = 0; i < layers.Length; i++)
        {
            float light = Mathf.Lerp(1f, darkest, Mathf.InverseLerp(layers[i].from, layers[i].to, dark.Progress));
            for (int j = 0; j < colors[i].Length; j++)
            {
                Color color = colors[i][j] * light;
                color.a = colors[i][j].a;
                layers[i].sprites[j].color = color;
            }
        }
    }
}
