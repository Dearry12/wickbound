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
    [SerializeField] private Button flashesButton;
    [SerializeField] private Text flashesLabel;
    [SerializeField] private Button controlsButton;
    [SerializeField] private Button backButton;

    [Header("Halaman Controls")]
    [SerializeField] private MenuPanel controlsPanel;
    [SerializeField] private Button controlsBackButton;

    [Header("Tinggi lilin saat menyala dan mati")]
    [SerializeField] private float onHeight = 52f;
    [SerializeField] private float offHeight = 26f;

    private void Awake()
    {
        var panel = GetComponent<MenuPanel>();
        vibrationButton.onClick.AddListener(ToggleVibration);
        hintsButton.onClick.AddListener(ToggleHints);
        flashesButton.onClick.AddListener(ToggleFlashes);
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

    private void ToggleFlashes()
    {
        GameSave.Data.reduceFlashes = !GameSave.Data.reduceFlashes;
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
        ShowSwitch(vibrationButton, vibrationLabel, TextId.Vibration, GameSave.Data.vibration);
        ShowSwitch(hintsButton, hintsLabel, TextId.TutorialHints, GameSave.Data.hints);
        ShowSwitch(flashesButton, flashesLabel, TextId.ReduceFlashes, GameSave.Data.reduceFlashes);
    }

    private void ShowSwitch(Button row, Text label, TextId setting, bool isOn)
    {
        label.text = GameText.Get(setting) + "\n" + GameText.Get(isOn ? TextId.On : TextId.Off);
        row.GetComponent<CandleRow>().SetHeight(isOn ? onHeight : offHeight);
    }
}
