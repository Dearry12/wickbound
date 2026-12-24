using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Satu halaman menu berisi lilin. Selalu ada yang terpilih, jadi menu bisa dipakai tanpa mouse.
// Esc atau tombol kanan controller kembali ke halaman sebelumnya.
public class MenuPanel : MonoBehaviour
{
    // Berjajar: kiri dan kanan berpindah. Daftar: atas dan bawah. Bebas: diatur Unity menurut letaknya.
    private enum Layout { Row, List, Free }

    [SerializeField] private Selectable first;
    [SerializeField] private MenuPanel previous; // kosong untuk halaman pertama
    [SerializeField] private Layout layout;
    [SerializeField] private float spacing = 110f; // jarak antarlilin yang berjajar

    private readonly List<CandleRow> rows = new List<CandleRow>();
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
        Arrange();
        SelectRow();
    }

    // Lilin yang disembunyikan tidak meninggalkan lubang, dan ujung kiri bersambung ke ujung kanan.
    public void Arrange()
    {
        rows.Clear();
        foreach (CandleRow row in GetComponentsInChildren<CandleRow>(false)) rows.Add(row);
        if (layout == Layout.Free) return;

        for (int i = 0; i < rows.Count; i++)
        {
            Selectable before = rows[(i + rows.Count - 1) % rows.Count].Item;
            Selectable after = rows[(i + 1) % rows.Count].Item;
            var navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = before, selectOnDown = after };

            // Lilin volume memakai atas dan bawah untuk mengubah tingginya, jadi tidak boleh pindah lilin.
            if (rows[i].Item is Slider) navigation.selectOnUp = navigation.selectOnDown = null;

            if (layout == Layout.Row)
            {
                navigation.selectOnLeft = before;
                navigation.selectOnRight = after;
                var place = (RectTransform)rows[i].transform;
                place.anchoredPosition = new Vector2(Mathf.Round((i - (rows.Count - 1) * 0.5f) * spacing), place.anchoredPosition.y);
            }

            rows[i].Item.navigation = navigation;
        }
    }

    private void SelectRow()
    {
        bool canReturn = lastSelected != null && lastSelected.activeInHierarchy;
        EventSystem.current.SetSelectedGameObject(canReturn ? lastSelected : first.gameObject);
    }
}
