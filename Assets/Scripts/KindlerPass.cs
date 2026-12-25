using System;
using UnityEngine;

// Pass the Flame: Kindler hanya punya satu api, dan senjatanya bergantian memakainya.
// Ketuk untuk senjata berikutnya. Tahan untuk memilih sambil waktu melambat.
[RequireComponent(typeof(KindlerWeapons), typeof(KindlerStrike), typeof(KindlerMovement))]
public class KindlerPass : MonoBehaviour
{
    [SerializeField] private CombatTuning tuning;
    [SerializeField] private Ember emberPrefab;
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private LayerMask groundLayer;

    // Titik asal apinya, dan true kalau Perfect Pass. Didengarkan oleh gambar, suara, dan animasi.
    public event Action<Vector2, bool> Passed;

    // Dibaca oleh gambar pilihan senjata.
    public bool IsChoosing { get; private set; }
    public WeaponData Choice { get; private set; }

    private KindlerWeapons weapons;
    private KindlerStrike strike;
    private KindlerMovement movement;
    private KindlerHealth health;
    private KindlerWick wick;
    private bool isHolding;
    private float holdTime;
    private float nextPassTime;
    private float nextFlameTime;
    private float nextPerfectTime;

    // Untuk HUD: apakah senjata yang ditinggalkan akan tetap menyala.
    public bool LeavesFlame => Time.time >= nextFlameTime && wick.Model.Value > 0f;

    // Letak setiap senjata di lingkaran pilihan. Selalu sama, supaya tangan pemain bisa mengingatnya.
    public static Vector2 SlotOf(WeaponKind kind)
    {
        switch (kind)
        {
            case WeaponKind.Taper: return Vector2.up;
            case WeaponKind.TwinSparks: return Vector2.right;
            case WeaponKind.LongMatch: return Vector2.down;
            default: return Vector2.left;
        }
    }

    private void Awake()
    {
        weapons = GetComponent<KindlerWeapons>();
        strike = GetComponent<KindlerStrike>();
        movement = GetComponent<KindlerMovement>();
        health = GetComponent<KindlerHealth>();
        wick = GetComponent<KindlerWick>();
    }

    private void OnDisable() => Cancel();

    private void Update()
    {
        bool isEscaping = IsChoosing && (KindlerInput.DashPressed || KindlerInput.JumpPressed);
        if (health.IsDying || KindlerInput.IsBlocked || weapons.Owned.Count < 2 || isEscaping)
        {
            Cancel();
            return;
        }

        if (KindlerInput.PassPressed && Time.time >= nextPassTime) OnPressed();
        if (!isHolding) return;

        holdTime += Time.unscaledDeltaTime;
        if (!KindlerInput.PassHeld) Release();
        else if (IsChoosing) Point();
        else if (holdTime >= tuning.passHoldTime) OpenChoice();
    }

    private void OnPressed()
    {
        // Tepat setelah pukulan kena: langsung berganti, tanpa menunggu tombolnya dilepas.
        bool isPerfect = Time.time - strike.LastHitTime <= tuning.perfectPassWindow && Time.time >= nextPerfectTime;
        if (isPerfect)
        {
            nextPerfectTime = Time.time + tuning.perfectPassCooldown;
            PassTo(weapons.Next, true);
            return;
        }

        isHolding = true;
        holdTime = 0f;
    }

    private void Release()
    {
        WeaponData chosen = IsChoosing ? Choice : weapons.Next;
        Cancel();
        if (chosen != weapons.Current) PassTo(chosen, false);
    }

    private void OpenChoice()
    {
        IsChoosing = true;
        KindlerInput.BeginChoosing();
        Choice = weapons.Current;
        if (CombatFeel.Instance != null) CombatFeel.Instance.HoldSlow(tuning.passSlowScale);
    }

    // Senjata yang letaknya paling searah. Arah lari yang sudah ditahan sejak tadi tidak ikut memilih.
    private void Point()
    {
        Vector2 aim = KindlerInput.ReadChoice();
        if (aim == Vector2.zero) return;

        float best = 0.5f; // kira-kira 60 derajat
        foreach (WeaponData weapon in weapons.Owned)
        {
            float match = Vector2.Dot(aim, SlotOf(weapon.kind));
            if (match <= best) continue;

            best = match;
            Choice = weapon;
        }
    }

    private void Cancel()
    {
        isHolding = false;
        if (!IsChoosing) return;

        IsChoosing = false;
        KindlerInput.EndChoosing();
        if (CombatFeel.Instance != null) CombatFeel.Instance.HoldSlow(1f);
    }

    private void PassTo(WeaponData next, bool isPerfect)
    {
        WeaponData old = weapons.Current;
        Vector2 from = transform.position;
        nextPassTime = Time.time + tuning.passCooldown;
        weapons.PassTo(next);
        strike.UseNewCooldown();

        // Menyerang dulu, baru meninggalkan api, supaya apinya tersisa untuk Burst berikutnya.
        if (isPerfect)
        {
            strike.StrikeOpening();
            wick.Model.Warm(tuning.perfectPassWick);
        }

        if (LeavesFlame && LeftFlame.Leave(emberPrefab, old, from, movement.Facing, tuning, enemyLayer, groundLayer))
        {
            nextFlameTime = Time.time + tuning.leftFlameCooldown;
        }

        Passed?.Invoke(from, isPerfect);
    }
}
