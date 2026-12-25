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
    private KindlerStrike strike;
    private KindlerAnimator animator;

    // Data untuk frame badan yang sedang tampil.
    public BodyAnchor Current { get; private set; }

    public Vector2 HandPosition => weapon.transform.position;

    private void Awake()
    {
        weapons = GetComponentInParent<KindlerWeapons>();
        strike = GetComponentInParent<KindlerStrike>();
        animator = GetComponent<KindlerAnimator>();
    }

    // Setiap senjata punya ayunannya sendiri: belati menggores bergantian, korek menusuk, sendok menghantam.
    private bool TryGetSwing(out WeaponSwing swing, out float progress)
    {
        swing = default;
        progress = animator.SwingProgress;
        if (progress < 0f || held.swings == null || held.swings.Length == 0) return false;

        swing = held.swings[strike.ComboStep];
        return true;
    }

    private static Vector2 Direction(float angle)
    {
        return new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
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
        float angle = striking ? anchor.weaponAngle : held.carryAngle;
        float offAngle = held.offHandAngle;
        Vector2 hand = anchor.hand;
        Vector2 offHand = anchor.offHand;
        if (striking && TryGetSwing(out WeaponSwing swing, out float progress))
        {
            // Cepat di awal, lalu mereda: ujungnya sudah di sasaran saat pukulannya kena.
            float eased = 1f - Mathf.Pow(1f - Mathf.Clamp01(progress * 1.5f), 3f);
            float up = strike.IsUpward ? 80f : 0f;
            angle = Mathf.Lerp(swing.from, swing.to, eased) + up;
            hand += Direction(angle) * (swing.reach * Mathf.Sin(Mathf.Clamp01(progress * 1.2f) * Mathf.PI));
            if (swing.offFrom != swing.offTo) offAngle = Mathf.Lerp(swing.offFrom, swing.offTo, eased) + up;
        }

        Hold(weapon, hand, angle, anchor.isPuddle ? null : held.inHand);
        Hold(offWeapon, offHand, offAngle, anchor.isPuddle ? null : held.inOffHand);
        weapon.sortingOrder = held.carriedBehind && !striking ? behindOrder : frontOrder;
    }
}
