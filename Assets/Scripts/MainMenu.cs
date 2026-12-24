using UnityEngine;
using UnityEngine.UI;

// Menu utama: satu sumbu kecil dalam gelap. Memilih mulai menyalakannya.
public class MainMenu : MonoBehaviour
{
    [SerializeField] private string gameScene = "SampleScene";
    [SerializeField] private ScreenFade fade;

    [Header("Baris menu")]
    [SerializeField] private Button startButton;
    [SerializeField] private Text startLabel;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button quitButton;

    [Header("Sumbu")]
    [SerializeField] private Image flame;

    // Mulai baru menghapus progres, jadi harus ditekan dua kali.
    private bool confirmingNewGame;

    private void Start()
    {
        GameSave.StopTracking();
        AudioListener.volume = GameSave.Data.volume;
        flame.enabled = false;

        bool hasProgress = GameSave.Data.hasProgress;
        continueButton.interactable = hasProgress;
        (hasProgress ? continueButton : startButton).Select();

        startButton.onClick.AddListener(OnStart);
        continueButton.onClick.AddListener(OnContinue);
        quitButton.onClick.AddListener(OnQuit);
    }

    private void OnStart()
    {
        if (fade.IsLeaving) return;

        if (GameSave.Data.hasProgress && !confirmingNewGame)
        {
            confirmingNewGame = true;
            startLabel.text = "HAPUS PROGRES? TEKAN LAGI";
            return;
        }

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
