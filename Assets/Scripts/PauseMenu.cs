using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Dipasang di HUD. Esc atau tombol Start menghentikan permainan. Controller yang tercabut juga.
// Berjalan setelah CombatFeel, supaya hit stop yang selesai tidak menjalankan waktu lagi.
[DefaultExecutionOrder(200)]
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private string menuScene = "MainMenu";
    [SerializeField] private ScreenFade fade;
    [SerializeField] private GameObject panel;
    [SerializeField] private MenuPanel mainPanel;
    [SerializeField] private MenuPanel settingsPanel;
    [SerializeField] private MenuPanel controlsPanel;
    [SerializeField] private MenuPanel movesPanel;
    [SerializeField] private MenuPanel weaponsPanel;
    [SerializeField] private KindlerWeapons weapons;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button movesButton;
    [SerializeField] private Button weaponsButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button menuButton;
    [SerializeField] private Text controllerLostLabel;

    private bool isPaused;

    private void Awake()
    {
        KindlerInput.IsPaused = false;
        panel.SetActive(false);
        resumeButton.onClick.AddListener(Resume);
        movesButton.onClick.AddListener(() => mainPanel.OpenNext(movesPanel));
        weaponsButton.onClick.AddListener(() => mainPanel.OpenNext(weaponsPanel));
        settingsButton.onClick.AddListener(() => mainPanel.OpenNext(settingsPanel));
        menuButton.onClick.AddListener(OpenMenu);
        InputSystem.onDeviceChange += OnDeviceChange;
    }

    private void OnDestroy()
    {
        InputSystem.onDeviceChange -= OnDeviceChange;
        KindlerInput.IsPaused = false;
        Time.timeScale = 1f;
    }

    private void Update()
    {
        if (fade.IsLeaving) return;

        if (!isPaused)
        {
            if (KindlerInput.PausePressed && !KindlerInput.IsWatching) Pause();
            return;
        }

        // Tersambung lagi: tulisannya hilang, dan controller langsung bisa dipakai.
        if (controllerLostLabel.enabled && Gamepad.current != null) controllerLostLabel.enabled = false;

        // Di halaman pertama, tombol kembali melanjutkan permainan. Halaman lain mengurusnya sendiri.
        if (mainPanel.IsOpen && !MenuPanel.ChangedThisFrame && (KindlerInput.PausePressed || KindlerInput.BackPressed)) Resume();
    }

    private void LateUpdate()
    {
        if (isPaused) Time.timeScale = 0f;
    }

    private void Pause()
    {
        isPaused = true;
        Time.timeScale = 0f;
        KindlerInput.IsPaused = true;
        GamepadRumble.Stop();
        panel.SetActive(true);
        settingsPanel.Close();
        controlsPanel.Close();
        movesPanel.Close();
        weaponsPanel.Close();
        weaponsButton.gameObject.SetActive(weapons.Owned.Count > 1);
        mainPanel.Open();
    }

    private void OnDeviceChange(InputDevice device, InputDeviceChange change)
    {
        bool isLost = change == InputDeviceChange.Removed || change == InputDeviceChange.Disconnected;
        if (!isLost || device != KindlerInput.ActiveGamepad || !KindlerInput.UsingGamepad || isPaused || fade.IsLeaving) return;

        Pause();
        controllerLostLabel.enabled = true;
    }

    private void Resume()
    {
        if (!isPaused || fade.IsLeaving) return;

        isPaused = false;
        Time.timeScale = 1f;
        if (CombatFeel.Instance != null) CombatFeel.Instance.ResumeTime();
        controllerLostLabel.enabled = false;
        panel.SetActive(false);
        StartCoroutine(UnblockInput());
    }

    // Satu frame kemudian, supaya tombol yang memilih Lanjutkan tidak ikut membuat Kindler lompat.
    private IEnumerator UnblockInput()
    {
        yield return null;
        if (!isPaused) KindlerInput.IsPaused = false;
    }

    private void OpenMenu()
    {
        fade.LoadScene(menuScene);
    }
}
