using System;
using System.Collections.Generic;
using UnityEngine;

// Serangan Kindler. Strike di dekat bara berubah menjadi Ignition Burst.
[RequireComponent(typeof(KindlerMovement))]
public class KindlerStrike : MonoBehaviour
{
    [Header("Strike")]
    [SerializeField] private Vector2 hitboxSize = new Vector2(1.4f, 1.2f);
    [SerializeField] private float hitboxOffset = 1f;
    [SerializeField] private float cooldown = 0.26f;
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
    public float ChargeTime { get; private set; }

    private KindlerMovement movement;
    private KindlerHealth health;
    private KindlerWick wick;
    private Ignition ignition;
    private KindlerPlunge plunge;
    private bool isHolding;
    private float nextStrikeTime;
    private float lastStrikeTime = float.NegativeInfinity;

    private void Awake()
    {
        movement = GetComponent<KindlerMovement>();
        health = GetComponent<KindlerHealth>();
        wick = GetComponent<KindlerWick>();
        ignition = GetComponent<Ignition>();
        plunge = GetComponent<KindlerPlunge>();
    }

    private void Update()
    {
        // Dash, terluka parah, dan menu jeda membatalkan pengisian.
        if (health.IsDying || movement.IsDashing || movement.IsPlunging || KindlerInput.IsBlocked)
        {
            CancelCharge();
            return;
        }

        if (KindlerInput.StrikePressed) OnPressed();
        UpdateCharge();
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
        if (isThird) Strike(tuning.strikeDamage, tuning.thirdStrikeKnockback, tuning.thirdStrikeReach);
        else Strike(tuning.strikeDamage, tuning.strikeKnockback, 0f);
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
        Strike(tuning.heavyDamage, tuning.heavyKnockback, tuning.heavyReach);
    }

    private void CancelCharge()
    {
        isHolding = false;
        ChargeTime = 0f;
    }

    // extraReach: seberapa jauh hitbox diperpanjang ke depan. Strike ke atas tidak berubah.
    private void Strike(int damage, float knockback, float extraReach)
    {
        nextStrikeTime = Time.time + cooldown;
        lastStrikeTime = Time.time;
        IsUpward = KindlerInput.UpHeld;

        Vector2 center = HitboxCenter();
        Vector2 size = IsUpward ? new Vector2(hitboxSize.y, hitboxSize.x) : hitboxSize;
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
            if (burning != null && hit != burning && IsInBlast(hit, blast)) continue;

            bool isBurst = hit == burning;
            Vector2 contact = hit.ClosestPoint(transform.position);
            bool worked = isBurst || hit.GetComponent<IStrikeTarget>().TakeHit(damage, movement.Facing, knockback, false, kind);
            anyWorked |= worked;

            if (worked) Hit?.Invoke(contact, isBurst);
            else Blocked?.Invoke(contact);
        }

        // Terakhir, supaya tebasan tidak mengenai musuh yang sudah terlempar.
        if (burning != null) ignition.Explode(ember, burning.GetComponent<IStrikeTarget>(), movement.Facing);
        else if (targets.Count > 0) wick.Model.GainStrike(!anyWorked); // Sekali per pukulan, berapa pun musuhnya.

        PlayFeel(targets.Count > 0, burning != null);
        Struck?.Invoke(targets.Count > 0);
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

    // Sama dengan cara Ignition mencari musuh: jarak ke tepi badannya.
    private bool IsInBlast(Collider2D hit, Vector2 blast)
    {
        return Vector2.Distance(hit.ClosestPoint(blast), blast) <= tuning.splashRadius;
    }

    private static void PlayFeel(bool hitSomething, bool burst)
    {
        if (!hitSomething || CombatFeel.Instance == null) return;

        if (burst) CombatFeel.Instance.PlayBurst();
        else CombatFeel.Instance.PlayStrike();
    }

    private Vector2 HitboxCenter()
    {
        Vector2 aim = IsUpward ? Vector2.up : Vector2.right * movement.Facing;
        return (Vector2)transform.position + aim * hitboxOffset;
    }

    // Kotak merah di Scene view, hanya untuk membantu tuning.
    private void OnDrawGizmosSelected()
    {
        float facing = movement != null ? movement.Facing : 1f;
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube((Vector2)transform.position + Vector2.right * (facing * hitboxOffset), hitboxSize);
    }
}
