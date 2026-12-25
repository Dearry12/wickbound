using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Akhir permainan: setelah kalimat penutup, dua bilah menawarkan kembali ke judul atau tinggal sebentar.
public class EndMenu : MonoBehaviour
{
    [SerializeField] private Furnace furnace;
    [SerializeField] private ScreenFade fade;
    [SerializeField] private string menuScene = "MainMenu";
    [SerializeField] private float delay = 6f;
    [SerializeField] private MenuPanel panel;
    [SerializeField] private Button titleButton;
    [SerializeField] private Button stayButton;

    private float timer;
    private bool wasShown;

    private void Awake()
    {
        titleButton.onClick.AddListener(() => fade.LoadScene(menuScene));
        stayButton.onClick.AddListener(() => StartCoroutine(Hide()));
    }

    private void Update()
    {
        if (!furnace.IsWorldLit || wasShown || KindlerInput.IsPaused) return;

        timer += Time.deltaTime;
        if (timer < delay) return;

        wasShown = true;
        KindlerInput.IsWatching = true;
        panel.Open();
    }

    // Tinggal menikmati kota yang menyala. Menu jeda tetap bisa dibuka untuk kembali.
    private IEnumerator Hide()
    {
        panel.Close();
        yield return null;
        KindlerInput.IsWatching = false;
    }
}
