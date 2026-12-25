using System;
using System.Collections.Generic;
using UnityEngine;

// Serangan Kindler. Strike di dekat bara berubah menjadi Ignition Burst.
[RequireComponent(typeof(KindlerMovement), typeof(KindlerWeapons))]
public class KindlerStrike : MonoBehaviour
{
    [Header("Strike")]
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private CombatTuning tuning;

    [Header("Rangkaian")]
    // Strike yang berjarak lebih lama dari ini mulai lagi dari tebasan pertama.
    [SerializeField] private float comboReset = 0.6f;

    // Diumumkan setiap Strike, untuk animasi. true kalau mengenai sesuatu.
    public event Action<bool> Struck;

    // Diumumkan untuk setiap sasaran yang kena: titik benturan, dan true kalau Burst.
    public event Action<Vector2, bool> Hit;

    // Pukulan yang memantul tanpa melukai: titik benturannya.
    public event Action<Vector2> Blocked;

    // Heavy Strike sudah siap dilepas. Didengarkan oleh efek dan suara.
    public event Action Charged;

    // Tebasan ke berapa dalam rangkaian: 0, 1, 2. Yang ketiga mendorong lebih jauh.
    public const int ComboLength = 3;
    public int ComboStep { get; private set; }

    // Dibaca oleh animasi dan efek.
    public bool IsHeavy { get; private set; }
    public bool IsUpward { get; private set; }
    public bool IsOpening { get; private set; } // pukulan pembuka dari Perfect Pass
    public float ChargeTime { get; private set; }

    private KindlerWeapons weapons;
    private KindlerMovement movement;
    private KindlerHealth health;
    private KindlerWick wick;
    private Ignition ignition;
    private KindlerPlunge plunge;
    private KindlerMelt melt;
    private bool isHolding;
    private bool isRising;
    private float reflectTimer;
    private Vector2 reflectOffset;
    private Vector2 reflectSize;
    private float nextStrikeTime;
    private float lastStrikeTime = float.NegativeInfinity;

    // Kapan terakhir sebuah pukulan kena. Dibaca oleh KindlerPass.
    public float LastHitTime { get; private set; } = float.NegativeInfinity;

    private void Awake()
    {
        weapons = GetComponent<KindlerWeapons>();
        movement = GetComponent<KindlerMovement>();
        health = GetComponent<KindlerHealth>();
        wick = GetComponent<KindlerWick>();
        ignition = GetComponent<Ignition>();
        plunge = GetComponent<KindlerPlunge>();
        melt = GetComponent<KindlerMelt>();
    }

    private void Update()
    {
        if (movement.IsMelted && KindlerInput.StrikePressed && melt.TryRisingStrike()) return;

        // Dash, terluka parah, gerakan khusus, dan menu jeda membatalkan pengisian.
        if (health.IsDying || movement.IsDashing || movement.IsPlunging || movement.IsTaken || KindlerInput.IsBlocked)
        {
            CancelCharge();
            return;
        }

        if (KindlerInput.StrikePressed) OnPressed();
        UpdateCharge();
        UpdateReflect();
    }

    private void OnPressed()
    {
        if (KindlerInput.DownHeld && !movement.IsGrounded)
        {
            plunge.Begin();
            return;
        }

        // Tebasan keluar saat tombol ditekan. Penahanan baru dihitung setelahnya.
        isHolding = true;
        ChargeTime = 0f;
        if (Time.time < nextStrikeTime) return;

        ComboStep = Time.time - lastStrikeTime < comboReset ? (ComboStep + 1) % ComboLength : 0;
        bool isThird = ComboStep == ComboLength - 1;
        IsHeavy = false;
        int damage = weapons.Current.comboDamage[ComboStep];
        if (isThird) Strike(damage, tuning.thirdStrikeKnockback, tuning.thirdStrikeReach);
        else Strike(damage, tuning.strikeKnockback, 0f);
    }

    // Setelah berganti, jeda senjata lama tidak boleh menahan senjata yang lebih cepat.
    public void UseNewCooldown()
    {
        nextStrikeTime = Mathf.Min(nextStrikeTime, lastStrikeTime + weapons.Current.cooldown);
    }

    // Senjata baru langsung menyerang, tanpa menunggu jeda senjata lama.
    public void StrikeOpening()
    {
        ComboStep = ComboLength - 1; // Strike berikutnya mulai lagi dari tebasan pertama.
        IsHeavy = false;
        IsOpening = true;
        Strike(weapons.Current.openingDamage, tuning.openingKnockback, weapons.Current.openingReach);
        IsOpening = false;
    }

    // Keluar dari Melt sambil menebas ke atas.
    public void StrikeRising()
    {
        ComboStep = ComboLength - 1;
        IsHeavy = false;
        isRising = true;
        Strike(weapons.Current.comboDamage[ComboStep], tuning.strikeKnockback, 0f);
        isRising = false;
    }

    private void UpdateCharge()
    {
        if (!isHolding) return;

        bool wasReady = ChargeTime >= tuning.heavyChargeTime;

        if (KindlerInput.StrikeHeld)
        {
            ChargeTime += Time.deltaTime;
            if (!wasReady && ChargeTime >= tuning.heavyChargeTime) Charged?.Invoke();
            return;
        }

        CancelCharge();
        if (!wasReady) return;

        ComboStep = ComboLength - 1; // Memakai tebasan paling berat.
        IsHeavy = true;
        Strike(weapons.Current.heavyDamage, tuning.heavyKnockback, tuning.heavyReach);
    }

    private void CancelCharge()
    {
        isHolding = false;
        ChargeTime = 0f;
    }

    // extraReach: seberapa jauh hitbox diperpanjang ke depan. Strike ke atas tidak berubah.
    private void Strike(int damage, float knockback, float extraReach)
    {
        WeaponData weapon = weapons.Current;
        nextStrikeTime = Time.time + weapon.cooldown;
        lastStrikeTime = Time.time;
        IsUpward = KindlerInput.UpHeld || isRising;
        knockback *= weapon.knockbackScale;

        Vector2 aim = IsUpward ? Vector2.up : Vector2.right * movement.Facing;
        Vector2 center = (Vector2)transform.position + aim * weapon.hitboxOffset;
        Vector2 size = IsUpward ? new Vector2(weapon.hitboxSize.y, weapon.hitboxSize.x) : weapon.hitboxSize;

        // Tebasan naik mulai dari lantai di depan Kindler.
        if (isRising)
        {
            size += new Vector2(1f, 0.8f);
            center += new Vector2(movement.Facing * 0.6f, -0.4f);
        }
        if (!IsUpward)
        {
            size.x += extraReach;
            center.x += movement.Facing * extraReach * 0.5f;
        }

        var targets = new List<Collider2D>();
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(center, size, 0f, enemyLayer))
        {
            if (hit.TryGetComponent(out IStrikeTarget _)) targets.Add(hit);
        }

        // Satu Strike meledakkan satu bara, di musuh yang paling dekat dengan baranya.
        Collider2D burning = FindBurning(targets, out Ember ember);
        Vector2 blast = burning != null ? (Vector2)ember.transform.position : Vector2.zero;

        HitKind kind = IsHeavy ? HitKind.Heavy : HitKind.Strike;
        bool anyWorked = false;

        foreach (Collider2D hit in targets)
        {
            // Musuh di sekitar bara sudah ditangani ledakannya.
            if (burning != null && hit != burning && ignition.IsInBlast(hit, blast, movement.Facing)) continue;

            bool isBurst = hit == burning;
            Vector2 contact = hit.ClosestPoint(transform.position);
            bool worked = isBurst || hit.GetComponent<IStrikeTarget>().TakeHit(damage, movement.Facing, knockback, false, kind);
            anyWorked |= worked;
            if (worked) LastHitTime = Time.time;
            if (weapon.coatTime > 0f && hit.TryGetComponent(out Enemy enemy)) enemy.Coat(weapon.coatTime);

            if (worked) Hit?.Invoke(contact, isBurst);
            else Blocked?.Invoke(contact);
        }

        // Terakhir, supaya tebasan tidak mengenai musuh yang sudah terlempar.
        if (burning != null) ignition.Explode(ember, burning.GetComponent<IStrikeTarget>(), movement.Facing);
        else if (targets.Count > 0) wick.Model.GainStrike(!anyWorked); // Sekali per pukulan, berapa pun musuhnya.

        // Tidak ada yang bisa diledakkan: bara yang kena tebasan melesat ke depan.
        Ember struck = burning == null ? FindStruckEmber(center, size) : null;
        if (struck != null) ignition.Shoot(struck, IsUpward);

        reflectTimer = tuning.reflectTime;
        reflectOffset = center - (Vector2)transform.position;
        reflectSize = size;

        PlayFeel(targets.Count > 0 || struck != null, burning != null);
        Struck?.Invoke(targets.Count > 0 || struck != null);
    }

    // Musuh hanya kena di saat tombol ditekan. Gumpal abu bergerak cepat dan datang miring,
    // jadi tebasannya tetap berlaku sebentar. Tanpa ini Strike yang tampak tepat bisa meleset.
    private void UpdateReflect()
    {
        if (reflectTimer <= 0f) return;

        reflectTimer -= Time.deltaTime;
        foreach (Collider2D hit in Physics2D.OverlapBoxAll((Vector2)transform.position + reflectOffset, reflectSize, 0f, enemyLayer))
        {
            if (!hit.TryGetComponent(out CinderBlob blob) || !blob.IsHostile) continue;

            blob.TakeHit(1, movement.Facing, 0f, false);
            wick.Model.GainStrike(false);
            PlayFeel(true, false);
            Hit?.Invoke(blob.transform.position, false);
        }
    }

    // Bara yang kena tebasan ini. Dipakai juga oleh BurstMarks, lewat CanShoot.
    private Ember FindStruckEmber(Vector2 center, Vector2 size)
    {
        var area = new Bounds(center, size + Vector2.one * (tuning.shotReach * 2f));
        Ember nearest = null;

        foreach (Ember ember in Ember.Active)
        {
            if (!ember.CanBeShot || !area.Contains(ember.transform.position)) continue;
            if (nearest == null || Distance(ember) < Distance(nearest)) nearest = ember;
        }

        return nearest;
    }

    private float Distance(Ember ember) => Vector2.Distance(ember.transform.position, transform.position);

    // Bara yang akan melesat kalau pemain menebas ke depan sekarang.
    public Ember EmberInReach
    {
        get
        {
            WeaponData weapon = weapons.Current;
            return FindStruckEmber((Vector2)transform.position + Vector2.right * (movement.Facing * weapon.hitboxOffset), weapon.hitboxSize);
        }
    }

    private Collider2D FindBurning(List<Collider2D> targets, out Ember ember)
    {
        Collider2D burning = null;
        ember = null;
        float nearest = float.PositiveInfinity;

        foreach (Collider2D hit in targets)
        {
            Ember candidate = Ember.FindNearest(hit.bounds, tuning.igniteRadius, out float distance);
            if (candidate == null || distance >= nearest) continue;

            nearest = distance;
            burning = hit;
            ember = candidate;
        }

        return burning;
    }

    private void PlayFeel(bool hitSomething, bool burst)
    {
        if (!hitSomething || CombatFeel.Instance == null) return;

        if (burst) CombatFeel.Instance.PlayBurst();
        else
        {
            WeaponData weapon = weapons.Current;
            Vector2 push = (IsUpward ? Vector2.up : Vector2.right * movement.Facing) * weapon.kick;
            CombatFeel.Instance.PlayWeapon(IsHeavy ? weapon.heavyStop : weapon.hitStop[ComboStep], weapon.shake, IsHeavy ? push * 2f : push);
        }
    }

    // Kotak merah di Scene view, hanya untuk membantu tuning.
    private void OnDrawGizmosSelected()
    {
        if (weapons == null || weapons.Current == null) return;

        WeaponData weapon = weapons.Current;
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube((Vector2)transform.position + Vector2.right * (movement.Facing * weapon.hitboxOffset), weapon.hitboxSize);
    }
}
