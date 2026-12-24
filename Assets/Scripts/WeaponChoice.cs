using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Memilih senjata di Rest Brazier yang sudah menyala. Baris yang belum ditemukan tidak terlihat.
public class WeaponChoice : MonoBehaviour
{
    [SerializeField] private KindlerWeapons player;
    [SerializeField] private MenuPanel panel;
    [SerializeField] private Button[] rows;    // urutannya sama dengan weapons
    [SerializeField] private WeaponData[] weapons;
    [SerializeField] private Text trait;

    private KindlerHealth health;

    public bool IsOpen => panel.IsOpen;

    private void Awake()
    {
        health = player.GetComponent<KindlerHealth>();
        for (int i = 0; i < rows.Length; i++)
        {
            WeaponKind kind = weapons[i].kind;
            rows[i].onClick.AddListener(() => Choose(kind));
        }
    }

    // Hanya ada gunanya kalau senjatanya lebih dari satu.
    public void Open()
    {
        if (player.Owned.Count < 2 || panel.IsOpen) return;

        for (int i = 0; i < rows.Length; i++)
        {
            rows[i].gameObject.SetActive(player.Has(weapons[i].kind));
            if (weapons[i] == player.Current) panel.SetFirst(rows[i]);
        }

        KindlerInput.IsWatching = true;
        health.IsProtected = true;
        panel.Open();
    }

    private void Update()
    {
        if (!panel.IsOpen) return;

        GameObject selected = EventSystem.current.currentSelectedGameObject;
        for (int i = 0; i < rows.Length; i++)
        {
            if (selected == rows[i].gameObject) trait.text = GameText.Get(weapons[i].trait);
        }

        if (KindlerInput.BackPressed && !MenuPanel.ChangedThisFrame) Close();
    }

    private void Choose(WeaponKind kind)
    {
        player.Equip(kind);
        Close();
    }

    private void Close()
    {
        panel.Close();
        StartCoroutine(ReturnControl());
    }

    // Satu frame kemudian, supaya tombol untuk memilih tidak ikut membuat Kindler melompat.
    private IEnumerator ReturnControl()
    {
        yield return null;
        KindlerInput.IsWatching = false;
        health.IsProtected = false;
    }
}
