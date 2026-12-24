using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Satu halaman menu. Selalu ada baris yang terpilih, jadi menu bisa dipakai tanpa mouse.
// Esc atau tombol kanan controller kembali ke halaman sebelumnya.
public class MenuPanel : MonoBehaviour
{
    [SerializeField] private Selectable first;
    [SerializeField] private MenuPanel previous; // kosong untuk halaman pertama

    private GameObject lastSelected;

    // Satu tekanan tombol hanya boleh menutup satu halaman.
    private static int changedFrame = -1;

    public bool IsOpen => gameObject.activeSelf;
    public static bool ChangedThisFrame => Time.frameCount == changedFrame;

    private void Update()
    {
        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected != null && selected.transform.IsChildOf(transform)) lastSelected = selected;
        else SelectRow();

        if (previous != null && KindlerInput.BackPressed && !ChangedThisFrame) Back();
    }

    // Mulai dari baris pertama, seperti baru dibuka.
    public void Open()
    {
        lastSelected = null;
        Show();
    }

    public void OpenNext(MenuPanel next)
    {
        gameObject.SetActive(false);
        next.previous = this;
        next.Open();
    }

    public void Back()
    {
        gameObject.SetActive(false);
        previous.Show(); // kembali ke baris yang tadi membukanya
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    public void SetFirst(Selectable row)
    {
        first = row;
    }

    private void Show()
    {
        changedFrame = Time.frameCount;
        gameObject.SetActive(true);
        SelectRow();
    }

    private void SelectRow()
    {
        EventSystem.current.SetSelectedGameObject(lastSelected != null ? lastSelected : first.gameObject);
    }
}
