using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Menu di Rest Brazier yang sudah menyala: senjata, gerakan, dan latihan dengan boneka.
public class RestMenu : MonoBehaviour
{
    [SerializeField] private KindlerWeapons player;
    [SerializeField] private GameObject curtain; // tirai gelap di belakang semua halaman
    [SerializeField] private MenuPanel mainPanel;
    [SerializeField] private MenuPanel movesPanel;
    [SerializeField] private MenuPanel weaponsPanel;
    [SerializeField] private Button weaponsButton;
    [SerializeField] private Button movesButton;
    [SerializeField] private Button practiceButton;
    [SerializeField] private Text practiceLabel;
    [SerializeField] private Button leaveButton;

    [Header("Latihan")]
    [SerializeField] private TrainingDummy dummyPrefab;
    [SerializeField] private float dummyDistance = 3f;
    [SerializeField] private float practiceRange = 14f; // lebih jauh dari ini, bonekanya hilang

    private KindlerHealth health;
    private KindlerMovement movement;
    private TrainingDummy dummy;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        health = player.GetComponent<KindlerHealth>();
        movement = player.GetComponent<KindlerMovement>();
        weaponsButton.onClick.AddListener(() => mainPanel.OpenNext(weaponsPanel));
        movesButton.onClick.AddListener(() => mainPanel.OpenNext(movesPanel));
        practiceButton.onClick.AddListener(TogglePractice);
        leaveButton.onClick.AddListener(Close);
    }

    public void Open()
    {
        if (IsOpen) return;

        IsOpen = true;
        KindlerInput.IsWatching = true;
        health.IsProtected = true;
        curtain.SetActive(true);
        weaponsButton.gameObject.SetActive(player.Owned.Count > 1);
        practiceLabel.text = GameText.Get(dummy == null ? TextId.Practice : TextId.StopPractice);
        mainPanel.SetFirst(player.Owned.Count > 1 ? weaponsButton : movesButton);
        mainPanel.Open();
    }

    private void Update()
    {
        if (dummy != null && Vector2.Distance(dummy.transform.position, player.transform.position) > practiceRange) StopPractice();
        if (IsOpen && mainPanel.IsOpen && KindlerInput.BackPressed && !MenuPanel.ChangedThisFrame) Close();
    }

    private void TogglePractice()
    {
        if (dummy == null)
        {
            Vector2 place = (Vector2)player.transform.position + Vector2.right * (movement.Facing * dummyDistance);
            dummy = Instantiate(dummyPrefab, place, Quaternion.identity);
        }
        else
        {
            StopPractice();
        }

        Close();
    }

    private void StopPractice()
    {
        Destroy(dummy.gameObject);
        dummy = null;
    }

    private void Close()
    {
        if (!IsOpen) return;

        mainPanel.Close();
        curtain.SetActive(false);
        StartCoroutine(ReturnControl());
    }

    // Satu frame kemudian, supaya tombol untuk memilih tidak ikut membuat Kindler melompat.
    private IEnumerator ReturnControl()
    {
        yield return null;
        IsOpen = false;
        KindlerInput.IsWatching = false;
        health.IsProtected = false;
    }
}
