using UnityEngine;
using UnityEngine.UI;

// Menu utama: satu sumbu kecil dalam gelap. Memilih mulai menyalakannya.
public class MainMenu : MonoBehaviour
{
    [SerializeField] private string gameScene = "SampleScene";
    [SerializeField] private ScreenFade fade;

    [Header("Halaman")]
    [SerializeField] private MenuPanel mainPanel;
    [SerializeField] private MenuPanel settingsPanel;
    [SerializeField] private MenuPanel startOverPanel;

    [Header("Baris menu")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;

    [Header("Konfirmasi mulai baru")]
    [SerializeField] private Button startOverButton;
    [SerializeField] private Button cancelButton;

    [Header("Sumbu")]
    [SerializeField] private Image flame;

    private void Start()
    {
        GameSave.StopTracking();
        flame.enabled = false;

        bool hasProgress = GameSave.Data.hasProgress;
        continueButton.interactable = hasProgress;
        mainPanel.SetFirst(hasProgress ? continueButton : startButton);
        mainPanel.Open();

        startButton.onClick.AddListener(OnStart);
        continueButton.onClick.AddListener(OnContinue);
        settingsButton.onClick.AddListener(() => mainPanel.OpenNext(settingsPanel));
        quitButton.onClick.AddListener(OnQuit);
        startOverButton.onClick.AddListener(StartNew);
        cancelButton.onClick.AddListener(startOverPanel.Back);
    }

    private void OnStart()
    {
        // Mulai baru menghapus progres, jadi ditanyakan dulu. Pilihan awalnya batal.
        if (GameSave.Data.hasProgress) mainPanel.OpenNext(startOverPanel);
        else StartNew();
    }

    private void StartNew()
    {
        if (fade.IsLeaving) return;

        GameSave.StartNew();
        EnterGame();
    }

    private void OnContinue()
    {
        if (fade.IsLeaving) return;

        GameSave.Continue();
        EnterGame();
    }

    private void EnterGame()
    {
        flame.enabled = true;
        fade.LoadScene(gameScene);
    }

    private void OnQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
