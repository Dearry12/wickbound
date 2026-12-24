using UnityEngine;

// Batang tudung The Snuffer, dari tangannya ke puncak tudung. Tudungnya bergerak bebas mengikuti serangan,
// jadi batangnya digambar ulang setiap frame dari potongan kecil yang selalu pas di kotak piksel.
[DefaultExecutionOrder(10)] // setelah EnemyVisual, supaya tangannya sudah di tempat terbaru
public class SnufferPole : MonoBehaviour
{
    private const float PixelsPerUnit = 32f;
    private const int MaxPieces = 160;

    [SerializeField] private EnemyVisual body;
    [SerializeField] private SpriteRenderer hood;
    [SerializeField] private Sprite piece;
    [SerializeField] private Material material;
    [SerializeField] private float buttLength = 0.5f; // yang menonjol di belakang tangan
    [SerializeField] private int sortingOrder = -1;

    private SpriteRenderer[] pieces;

    private void Awake()
    {
        pieces = new SpriteRenderer[MaxPieces];

        for (int i = 0; i < pieces.Length; i++)
        {
            pieces[i] = new GameObject("Batang").AddComponent<SpriteRenderer>();
            pieces[i].transform.SetParent(transform);
            pieces[i].sprite = piece;
            pieces[i].sharedMaterial = material;
            pieces[i].color = Color.clear; // tanpa campuran warna
            pieces[i].sortingOrder = sortingOrder;
            pieces[i].enabled = false;
        }
    }

    private void LateUpdate()
    {
        Vector2 hand = body.Hand;
        Vector2 top = new Vector2(hood.bounds.center.x, hood.bounds.max.y);
        Vector2 start = hand - (top - hand).normalized * buttLength;

        // Satu potongan setiap dua piksel, atau lebih jarang kalau batangnya sangat panjang.
        float length = Vector2.Distance(start, top) * PixelsPerUnit;
        int count = Mathf.Min(Mathf.CeilToInt(length / 2f), pieces.Length);

        for (int i = 0; i < pieces.Length; i++)
        {
            pieces[i].enabled = hood.enabled && i < count;
            if (!pieces[i].enabled) continue;

            Vector2 point = Vector2.Lerp(start, top, i / (float)count) * PixelsPerUnit;
            pieces[i].transform.position = new Vector2(Mathf.Round(point.x), Mathf.Round(point.y)) / PixelsPerUnit;
        }
    }
}
