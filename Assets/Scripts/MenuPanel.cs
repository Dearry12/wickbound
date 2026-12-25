using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Satu halaman menu berisi bilah. Selalu ada yang terpilih, jadi menu bisa dipakai tanpa mouse.
// Esc atau tombol kanan controller kembali ke halaman sebelumnya.
// Letak bilahnya diatur VerticalLayoutGroup, jadi yang disembunyikan tidak meninggalkan lubang.
public class MenuPanel : MonoBehaviour
{
    // Daftar: atas dan bawah berpindah. Bebas: diatur Unity menurut letaknya.
    private enum Layout { List, Free }

    [SerializeField] private Selectable first;
    [SerializeField] private MenuPanel previous; // kosong untuk halaman pertama
    [SerializeField] private Layout layout;

    private readonly List<Selectable> rows = new List<Selectable>();
    private GameObject lastSelected;

    // Satu tekanan tombol hanya boleh menutup satu halaman.
    private static int changedFrame = -1;

    public bool IsOpen => gameObject.activeSelf;
    public static bool ChangedThisFrame => Time.frameCount == changedFrame;

    private void Update()
    {
        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected != null && selected.transform.IsChildOf(transform))
        {
            if (selected != lastSelected) MenuSounds.Move();
            lastSelected = selected;
        }
        else
        {
            SelectRow();
        }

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
        MenuSounds.Back();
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
        LinkRows();
        SelectRow();
    }

    // Bilah paling bawah bersambung ke yang paling atas. Yang redup atau disembunyikan dilewati.
    // Kiri dan kanan sengaja kosong: hanya itu yang menggeser volume, jadi atas dan bawah tidak pernah mengubahnya.
    private void LinkRows()
    {
        if (layout == Layout.Free) return;

        rows.Clear();
        foreach (MenuRow row in GetComponentsInChildren<MenuRow>(false))
        {
            if (row.Item.IsInteractable()) rows.Add(row.Item);
        }

        for (int i = 0; i < rows.Count; i++)
        {
            rows[i].navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = rows[(i + rows.Count - 1) % rows.Count],
                selectOnDown = rows[(i + 1) % rows.Count]
            };
        }
    }

    private void SelectRow()
    {
        bool canReturn = lastSelected != null && lastSelected.activeInHierarchy;
        GameObject row = canReturn ? lastSelected : first.gameObject;
        lastSelected = row; // dipilih oleh menu, bukan oleh pemain, jadi tidak berbunyi
        EventSystem.current.SetSelectedGameObject(row);
    }
}
