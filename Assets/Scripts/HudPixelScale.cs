using UnityEngine;
using UnityEngine.Rendering.Universal;

// Dipasang di Canvas. Satu piksel UI selalu sama besar dengan satu piksel game,
// jadi UI tetap tajam di semua ukuran layar.
// Berjalan paling akhir, setelah kamera selesai mengikuti Kindler dan bergetar.
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(Canvas))]
public class HudPixelScale : MonoBehaviour
{
    [SerializeField] private PixelPerfectCamera pixelCamera;
    [SerializeField] private RectTransform content;  // induk semua bagian UI

    private Canvas canvas;

    private void Awake()
    {
        canvas = GetComponent<Canvas>();
    }

    private void LateUpdate()
    {
        canvas.scaleFactor = Mathf.Max(1, pixelCamera.pixelRatio);

        // Pixel Perfect Camera menggambar dari posisi yang dibulatkan ke piksel, sedangkan
        // Canvas ikut posisi aslinya. Selisihnya digeser balik supaya UI tidak bergetar.
        Vector3 position = pixelCamera.transform.position;
        Vector2 difference = pixelCamera.RoundToPixel(position) - position;
        content.anchoredPosition = difference * pixelCamera.assetsPPU;
    }
}
