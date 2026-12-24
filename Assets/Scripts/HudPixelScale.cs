using UnityEngine;
using UnityEngine.Rendering.Universal;

// Dipasang di Canvas. Menyamakan ukuran UI dengan gambar game, yang selalu selebar atau setinggi layar.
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
        // Gambar game diperbesar sampai memenuhi layar, jadi perbesaran UI dihitung dengan cara yang sama.
        Vector2 screen = canvas.renderingDisplaySize;
        float fit = Mathf.Min(screen.x / pixelCamera.refResolutionX, screen.y / pixelCamera.refResolutionY);
        canvas.scaleFactor = fit * pixelCamera.assetsPPU / PixelArt.World;

        // Pixel Perfect Camera menggambar dari posisi yang dibulatkan ke piksel, sedangkan
        // Canvas ikut posisi aslinya. Selisihnya digeser balik supaya UI tidak bergetar.
        Vector3 position = pixelCamera.transform.position;
        Vector2 difference = pixelCamera.RoundToPixel(position) - position;
        content.anchoredPosition = difference * PixelArt.World;
    }
}
