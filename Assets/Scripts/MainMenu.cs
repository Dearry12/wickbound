using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Layar judul: pilihan utama di kiri, pilihan kecil di bawahnya, dan Kindler di kanan.
public class MainMenu : MonoBehaviour
{
    [SerializeField] private string gameScene = "SampleScene";
    [SerializeField] private ScreenFade fade;

    [Header("Halaman")]
    [SerializeField] private MenuPanel mainPanel;
    [SerializeField] private MenuPanel settingsPanel;
    [SerializeField] private MenuPanel startOverPanel;
    [SerializeField] private MenuPanel movesPanel;
    [SerializeField] private MenuPanel creditsPanel;

    [Header("Baris menu")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button storyButton;
    [SerializeField] private Button movesButton;
    [SerializeField] private Button creditsButton;

    [Header("Credits")]
    [SerializeField] private Button creditsBackButton;

    [Header("Konfirmasi mulai baru")]
    [SerializeField] private Button startOverButton;
    [SerializeField] private Button cancelButton;

    [Header("Api")]
    [SerializeField] private FlameCursor flame;
    [SerializeField] private float blowTime = 0.35f; // apinya padam dulu, baru layarnya gelap

    private bool isEntering;

    private void Start()
    {
        GameSave.StopTracking();
        bool hasProgress = GameSave.Data.hasProgress;
        continueButton.interactable = hasProgress; // tanpa simpanan: tetap terlihat, tetapi redup
        mainPanel.SetFirst(hasProgress ? continueButton : startButton);
        mainPanel.Open();

        startButton.onClick.AddListener(OnStart);
        continueButton.onClick.AddListener(OnContinue);
        settingsButton.onClick.AddListener(() => mainPanel.OpenNext(settingsPanel));
        movesButton.onClick.AddListener(() => mainPanel.OpenNext(movesPanel));
        creditsButton.onClick.AddListener(() => mainPanel.OpenNext(creditsPanel));
        creditsBackButton.onClick.AddListener(creditsPanel.Back);
        storyButton.onClick.AddListener(OnStory);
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
        if (fade.IsLeaving || isEntering) return;

        GameSave.StartNew();
        Intro.Next = IntroMode.Opening;
        flame.BlowOut();
        StartCoroutine(EnterGame(blowTime));
    }

    // Memutar pembukanya lagi, tanpa menyentuh progres.
    private void OnStory()
    {
        if (fade.IsLeaving || isEntering) return;

        Intro.Next = IntroMode.Replay;
        StartCoroutine(EnterGame(0f));
    }

    private void OnContinue()
    {
        if (fade.IsLeaving || isEntering) return;

        GameSave.Continue();
        StartCoroutine(EnterGame(0f));
    }

    private IEnumerator EnterGame(float wait)
    {
        isEntering = true;
        yield return new WaitForSecondsRealtime(wait);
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
