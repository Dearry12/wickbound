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
    [SerializeField] private float restAngle;      // sudut di luar frame Strike

    private KindlerWeapons weapons;
    private Sprite held;

    // Data untuk frame badan yang sedang tampil.
    public BodyAnchor Current { get; private set; }

    public Vector2 HandPosition => weapon.transform.position;

    private void Awake()
    {
        weapons = GetComponentInParent<KindlerWeapons>();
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

        // Pivot sprite senjata ada di gagangnya, jadi ia berputar di dalam genggaman.
        float angle = anchor.hasWeaponAngle ? anchor.weaponAngle : restAngle;
        weapon.transform.localPosition = anchor.hand;
        weapon.transform.localRotation = Quaternion.Euler(0f, 0f, angle);

        // Senjata baru terlihat di tangan setelah momennya, bukan sebelumnya.
        if (!PowerMoment.IsReceiving) held = weapons.Current.inHand;
        weapon.sprite = anchor.isPuddle ? null : held;
    }
}
