using UnityEngine;
using UnityEngine.UI;

// Halaman Settings. Dipakai menu utama dan menu pause.
[RequireComponent(typeof(MenuPanel))]
public class SettingsMenu : MonoBehaviour
{
    [SerializeField] private Button vibrationButton;
    [SerializeField] private Text vibrationLabel;
    [SerializeField] private Rumble vibrationSample = new Rumble { heavy = 0.3f, light = 0.5f, duration = 0.2f };
    [SerializeField] private Button controlsButton;
    [SerializeField] private Button backButton;

    [Header("Halaman Controls")]
    [SerializeField] private MenuPanel controlsPanel;
    [SerializeField] private Button controlsBackButton;

    private void Awake()
    {
        var panel = GetComponent<MenuPanel>();
        vibrationButton.onClick.AddListener(ToggleVibration);
        controlsButton.onClick.AddListener(() => panel.OpenNext(controlsPanel));
        backButton.onClick.AddListener(panel.Back);
        controlsBackButton.onClick.AddListener(controlsPanel.Back);
    }

    private void OnEnable()
    {
        ShowVibration();
    }

    private void ToggleVibration()
    {
        GameSave.Data.vibration = !GameSave.Data.vibration;
        GameSave.Write();
        ShowVibration();
        GamepadRumble.Play(vibrationSample); // langsung terasa kalau baru dinyalakan
    }

    private void ShowVibration()
    {
        vibrationLabel.text = GameText.Get(TextId.Vibration) + ": " + GameText.Get(GameSave.Data.vibration ? TextId.On : TextId.Off);
    }
}
