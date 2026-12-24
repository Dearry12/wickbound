using UnityEngine;
using UnityEngine.UI;

// Halaman Settings. Dipakai menu utama dan menu pause.
[RequireComponent(typeof(MenuPanel))]
public class SettingsMenu : MonoBehaviour
{
    [SerializeField] private Button vibrationButton;
    [SerializeField] private Text vibrationLabel;
    [SerializeField] private Rumble vibrationSample = new Rumble { heavy = 0.3f, light = 0.5f, duration = 0.2f };
    [SerializeField] private Button hintsButton;
    [SerializeField] private Text hintsLabel;
    [SerializeField] private Button controlsButton;
    [SerializeField] private Button backButton;

    [Header("Halaman Controls")]
    [SerializeField] private MenuPanel controlsPanel;
    [SerializeField] private Button controlsBackButton;

    private void Awake()
    {
        var panel = GetComponent<MenuPanel>();
        vibrationButton.onClick.AddListener(ToggleVibration);
        hintsButton.onClick.AddListener(ToggleHints);
        controlsButton.onClick.AddListener(() => panel.OpenNext(controlsPanel));
        backButton.onClick.AddListener(panel.Back);
        controlsBackButton.onClick.AddListener(controlsPanel.Back);
    }

    private void OnEnable()
    {
        ShowSwitches();
    }

    private void ToggleHints()
    {
        GameSave.Data.hints = !GameSave.Data.hints;
        GameSave.Write();
        ShowSwitches();
    }

    private void ToggleVibration()
    {
        GameSave.Data.vibration = !GameSave.Data.vibration;
        GameSave.Write();
        ShowSwitches();
        GamepadRumble.Play(vibrationSample); // langsung terasa kalau baru dinyalakan
    }

    private void ShowSwitches()
    {
        vibrationLabel.text = Describe(TextId.Vibration, GameSave.Data.vibration);
        hintsLabel.text = Describe(TextId.TutorialHints, GameSave.Data.hints);
    }

    private static string Describe(TextId setting, bool isOn)
    {
        return GameText.Get(setting) + ": " + GameText.Get(isOn ? TextId.On : TextId.Off);
    }
}
