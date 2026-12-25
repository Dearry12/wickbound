using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Halaman Weapons: senjata yang sudah ditemukan tersusun sebagai bilah. Memilihnya langsung memakainya.
[RequireComponent(typeof(MenuPanel))]
public class WeaponsPage : MonoBehaviour
{
    [SerializeField] private KindlerWeapons player;
    [SerializeField] private Button[] rows;    // urutannya sama dengan weapons
    [SerializeField] private WeaponData[] weapons;
    [SerializeField] private Text title;
    [SerializeField] private Text trait;
    [SerializeField] private Button backRow;

    private void Awake()
    {
        var panel = GetComponent<MenuPanel>();
        backRow.onClick.AddListener(panel.Back);
        for (int i = 0; i < rows.Length; i++)
        {
            WeaponKind kind = weapons[i].kind;
            rows[i].onClick.AddListener(() =>
            {
                player.Equip(kind);
                panel.Back();
            });
        }
    }

    private void OnEnable()
    {
        for (int i = 0; i < rows.Length; i++)
        {
            rows[i].gameObject.SetActive(player.Has(weapons[i].kind));
            if (weapons[i] == player.Current) GetComponent<MenuPanel>().SetFirst(rows[i]);
        }
    }

    private void Update()
    {
        GameObject selected = EventSystem.current.currentSelectedGameObject;
        bool isWeapon = false;
        for (int i = 0; i < rows.Length; i++)
        {
            if (selected != rows[i].gameObject) continue;

            isWeapon = true;
            title.text = GameText.Get(weapons[i].title);
            trait.text = GameText.Get(weapons[i].trait);
        }

        title.enabled = trait.enabled = isWeapon;
    }
}
