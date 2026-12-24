using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Dipasang di HUD. Esc atau tombol Start menghentikan permainan.
// Berjalan setelah CombatFeel, supaya hit stop yang selesai tidak menjalankan waktu lagi.
[DefaultExecutionOrder(200)]
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private string menuScene = "MainMenu";
    [SerializeField] private ScreenFade fade;
    [SerializeField] private GameObject panel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button menuButton;

    private bool isPaused;

    private void Awake()
    {
        KindlerInput.IsBlocked = false;
        panel.SetActive(false);
        resumeButton.onClick.AddListener(Resume);
        menuButton.onClick.AddListener(OpenMenu);
    }

    private void OnDestroy()
    {
        KindlerInput.IsBlocked = false;
        Time.timeScale = 1f;
    }

    private void Update()
    {
        if (!KindlerInput.PausePressed || fade.IsLeaving) return;

        if (isPaused) Resume();
        else Pause();
    }

    private void LateUpdate()
    {
        if (isPaused) Time.timeScale = 0f;
    }

    private void Pause()
    {
        isPaused = true;
        Time.timeScale = 0f;
        KindlerInput.IsBlocked = true;
        panel.SetActive(true);
        resumeButton.Select();
    }

    private void Resume()
    {
        if (!isPaused || fade.IsLeaving) return;

        isPaused = false;
        Time.timeScale = 1f;
        panel.SetActive(false);
        StartCoroutine(UnblockInput());
    }

    // Satu frame kemudian, supaya tombol yang memilih Lanjutkan tidak ikut membuat Kindler lompat.
    private IEnumerator UnblockInput()
    {
        yield return null;
        if (!isPaused) KindlerInput.IsBlocked = false;
    }

    private void OpenMenu()
    {
        fade.LoadScene(menuScene);
    }
}
