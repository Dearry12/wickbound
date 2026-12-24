using UnityEngine;

// Dipasang di KindlerVisual. Menempelkan bagian Kindler ke titik anchor frame badan.
// Berjalan sebelum script tampilan lain, karena mereka membaca Current.
[DefaultExecutionOrder(-10)]
public class KindlerRig : MonoBehaviour
{
    [SerializeField] private KindlerAnchorData data;
    [SerializeField] private SpriteRenderer body;  // badan (yang dianimasikan)
    [SerializeField] private Transform head;       // kepala (anak dari badan)

    [Header("Senjata")]
    [SerializeField] private SpriteRenderer weapon;
    [SerializeField] private SpriteRenderer offWeapon; // belati kedua, di tangan yang dekat ke layar
    [SerializeField] private int frontOrder = 13;
    [SerializeField] private int behindOrder = 8;

    private KindlerWeapons weapons;
    private WeaponData held;

    // Data untuk frame badan yang sedang tampil.
    public BodyAnchor Current { get; private set; }

    public Vector2 HandPosition => weapon.transform.position;

    private void Awake()
    {
        weapons = GetComponentInParent<KindlerWeapons>();
    }

    private static void Hold(SpriteRenderer item, Vector2 hand, float angle, Sprite picture)
    {
        item.transform.localPosition = hand;
        item.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        item.sprite = picture;
    }

    // LateUpdate jalan SETELAH Animator mengganti sprite,
    // jadi kita selalu membaca frame yang benar
    private void LateUpdate()
    {
        BodyAnchor anchor = data.FindBody(body.sprite);
        if (anchor == null) return;

        Current = anchor;
        head.localPosition = anchor.head;
        head.localRotation = Quaternion.Euler(0f, 0f, anchor.headAngle);

        // Senjata baru terlihat di tangan setelah momennya, bukan sebelumnya.
        if (!PowerMoment.IsReceiving || held == null) held = weapons.Current;

        // Pivot sprite senjata ada di gagangnya, jadi ia berputar di dalam genggaman.
        // Di luar tebasan, setiap senjata dibawa dengan caranya sendiri supaya siluetnya langsung dikenali.
        bool striking = anchor.hasWeaponAngle;
        Hold(weapon, anchor.hand, striking ? anchor.weaponAngle : held.carryAngle, anchor.isPuddle ? null : held.inHand);
        Hold(offWeapon, anchor.offHand, held.offHandAngle, anchor.isPuddle ? null : held.inOffHand);
        weapon.sortingOrder = held.carriedBehind && !striking ? behindOrder : frontOrder;
    }
}
