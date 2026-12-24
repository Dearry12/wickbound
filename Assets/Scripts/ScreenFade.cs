using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Layar hitam di atas segalanya. Terbuka saat scene mulai, menutup sebelum pindah scene.
[RequireComponent(typeof(Image))]
public class ScreenFade : MonoBehaviour
{
    [SerializeField] private float duration = 0.4f;

    private Image black;
    private float darkness = 1f;
    private string nextScene;

    public bool IsLeaving => nextScene != null;

    private void Awake()
    {
        black = GetComponent<Image>();
        Show();
    }

    // Waktu tanpa skala, karena pause menghentikan Time.deltaTime.
    private void Update()
    {
        // Frame pertama setelah memuat scene bisa sangat panjang, jadi langkahnya dibatasi.
        float step = Mathf.Min(Time.unscaledDeltaTime, 0.05f) / duration;
        darkness = Mathf.MoveTowards(darkness, IsLeaving ? 1f : 0f, step);
        Show();

        if (IsLeaving && darkness >= 1f) SceneManager.LoadScene(nextScene);
    }

    public void LoadScene(string sceneName)
    {
        if (!IsLeaving) nextScene = sceneName;
    }

    private void Show()
    {
        black.color = new Color(0f, 0f, 0f, darkness);
        black.enabled = darkness > 0f;
        black.raycastTarget = IsLeaving; // Tombol tidak bisa diklik lagi saat layar menutup.
    }
}
