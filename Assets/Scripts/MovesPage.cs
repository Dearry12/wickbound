using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Halaman Moves: semua gerakan yang sudah dipelajari. Echo memperagakan yang sedang dipilih,
// dan tombolnya menyala tepat saat ditekan.
[RequireComponent(typeof(MenuPanel))]
public class MovesPage : MonoBehaviour
{
    [SerializeField] private MoveBook book;
    [SerializeField] private LessonLog log;   // kosong di layar judul: dibaca dari simpanan
    [SerializeField] private Button[] rows;  // satu untuk setiap isi buku, urutannya sama
    [SerializeField] private Button backRow;

    [Header("Peragaan")]
    [SerializeField] private GameObject preview; // hilang selama Back yang dipilih
    [SerializeField] private Text empty;         // tampil selama belum ada gerakan yang dipelajari
    [SerializeField] private EchoImage echo;
    [SerializeField] private Text title;
    [SerializeField] private Text use;
    [SerializeField] private HudKey[] keys;

    private static readonly Color Pressed = Color.white;
    private static readonly Color Resting = new Color(0.55f, 0.55f, 0.6f, 1f);

    private MenuPanel panel;

    private void Awake()
    {
        panel = GetComponent<MenuPanel>();
        backRow.onClick.AddListener(panel.Back);
    }

    // Sebelum MenuPanel memilih baris pertama.
    private void OnEnable()
    {
        int shown = 0;
        for (int i = 0; i < rows.Length; i++)
        {
            bool isLearned = IsLearned(book.entries[i].lesson);
            rows[i].gameObject.SetActive(isLearned);
            if (!isLearned) continue;

            if (shown == 0) GetComponent<MenuPanel>().SetFirst(rows[i]);
            shown++;
        }

        empty.enabled = shown == 0;
        if (shown == 0) GetComponent<MenuPanel>().SetFirst(backRow);
    }

    private bool IsLearned(Lesson lesson)
    {
        return log != null ? log.IsDone(lesson) : GameSave.Data.lessons.Contains(lesson.ToString());
    }

    private void Update()
    {
        GameObject selected = EventSystem.current.currentSelectedGameObject;
        preview.SetActive(selected != backRow.gameObject);
        for (int i = 0; i < rows.Length; i++)
        {
            if (selected == rows[i].gameObject) Show(book.entries[i]);
        }

        for (int i = 0; i < keys.Length; i++) keys[i].GetComponent<Image>().color = IsPressed(i) ? Pressed : Resting;
    }

    private GameAction[] buttons = new GameAction[0];

    private bool IsPressed(int index) => index < buttons.Length && EchoClip.IsHeld(echo.Shown, buttons[index]);

    private void Show(MoveBook.Entry entry)
    {
        title.text = GameText.Get(entry.title);
        use.text = GameText.Get(entry.use);
        buttons = entry.buttons;
        echo.Play(entry.echo);

        for (int i = 0; i < keys.Length; i++)
        {
            keys[i].gameObject.SetActive(i < buttons.Length);
            if (i < buttons.Length) keys[i].SetAction(buttons[i]);
        }
    }
}
