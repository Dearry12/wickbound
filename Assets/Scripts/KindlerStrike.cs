using System;
using UnityEngine;

// Serangan Kindler. Strike di dekat bara berubah menjadi Ignition Burst.
[RequireComponent(typeof(KindlerMovement))]
public class KindlerStrike : MonoBehaviour
{
    [Header("Strike")]
    [SerializeField] private Vector2 hitboxSize = new Vector2(1.4f, 1.2f);
    [SerializeField] private float hitboxOffset = 1f;
    [SerializeField] private float cooldown = 0.26f;
    [SerializeField] private int strikeDamage = 1;
    [SerializeField] private float strikeKnockback = 0.4f;
    [SerializeField] private LayerMask enemyLayer;

    [Header("Rangkaian")]
    // Strike yang berjarak lebih lama dari ini mulai lagi dari tebasan pertama.
    [SerializeField] private float comboReset = 0.6f;

    [Header("Gambar tebasan")]
    [SerializeField] private float slashDuration = 0.08f;
    [SerializeField] private Sprite strikeSlash;
    [SerializeField] private Sprite burstSlash;
    [SerializeField] private Material slashMaterial;

    [Header("Ignition Burst")]
    [SerializeField] private float igniteRadius = 1.5f;
    [SerializeField] private int burstDamage = 4;
    [SerializeField] private float burstKnockback = 3f;

    // Diumumkan setiap Strike, untuk animasi. true kalau mengenai sesuatu.
    public event Action<bool> Struck;

    // Diumumkan untuk setiap sasaran yang kena: titik benturan, dan true kalau Burst.
    public event Action<Vector2, bool> Hit;

    // Tebasan ke berapa dalam rangkaian: 0, 1, 2. Hanya untuk animasi dan suara, damage tetap sama.
    public const int ComboLength = 3;
    public int ComboStep { get; private set; }

    private KindlerMovement movement;
    private KindlerHealth health;
    private KindlerWick wick;
    private float nextStrikeTime;
    private float lastStrikeTime = float.NegativeInfinity;
    private SpriteRenderer slash;
    private float slashTimer;

    private void Awake()
    {
        movement = GetComponent<KindlerMovement>();
        health = GetComponent<KindlerHealth>();
        wick = GetComponent<KindlerWick>();
        slash = CreateSlash();
    }

    private void Update()
    {
        slashTimer -= Time.deltaTime;
        slash.enabled = slashTimer > 0f;

        if (!KindlerInput.StrikePressed) return;
        if (health.IsDying || movement.IsDashing || Time.time < nextStrikeTime) return;

        nextStrikeTime = Time.time + cooldown;
        ComboStep = Time.time - lastStrikeTime < comboReset ? (ComboStep + 1) % ComboLength : 0;
        lastStrikeTime = Time.time;
        Strike();
    }

    private void Strike()
    {
        Collider2D[] hits = Physics2D.OverlapBoxAll(HitboxCenter(movement.Facing), hitboxSize, 0f, enemyLayer);

        bool hitSomething = false;
        bool burst = false;

        foreach (Collider2D hit in hits)
        {
            if (!hit.TryGetComponent(out IStrikeTarget target)) continue;
            hitSomething = true;
            Vector2 contact = hit.ClosestPoint(transform.position);

            Ember ember = Ember.FindNearest(hit.transform.position, igniteRadius);

            if (ember != null)
            {
                burst = true;
                ember.Extinguish();
                target.TakeHit(burstDamage, movement.Facing, burstKnockback, true);
                Hit?.Invoke(contact, true);
            }
            else
            {
                target.TakeHit(strikeDamage, movement.Facing, strikeKnockback, false);
                Hit?.Invoke(contact, false);
            }
        }

        // Wick bertambah sekali per pukulan, berapa pun musuh yang kena.
        if (burst) wick.Model.GainBurst();
        else if (hitSomething) wick.Model.GainStrike();

        ShowSlash(burst);
        PlayFeel(hitSomething, burst);
        Struck?.Invoke(hitSomething);
    }

    private static void PlayFeel(bool hitSomething, bool burst)
    {
        if (!hitSomething || CombatFeel.Instance == null) return;

        if (burst) CombatFeel.Instance.PlayBurst();
        else CombatFeel.Instance.PlayStrike();
    }

    // Gambar tebasan selalu seukuran hitbox, jadi yang terlihat sama dengan yang kena.
    private void ShowSlash(bool burst)
    {
        slash.transform.position = HitboxCenter(movement.Facing);
        slash.sprite = burst ? burstSlash : strikeSlash;
        slash.flipX = movement.Facing < 0f;

        Vector2 size = slash.sprite.bounds.size;
        slash.transform.localScale = new Vector3(hitboxSize.x / size.x, hitboxSize.y / size.y, 1f);

        slash.enabled = true;
        slashTimer = slashDuration;
    }

    private SpriteRenderer CreateSlash()
    {
        var renderer = new GameObject("Slash").AddComponent<SpriteRenderer>();
        renderer.sharedMaterial = slashMaterial;
        renderer.sortingOrder = 8; // di depan musuh, di belakang Kindler
        renderer.enabled = false;
        return renderer;
    }

    private Vector2 HitboxCenter(float facing)
    {
        return (Vector2)transform.position + Vector2.right * (facing * hitboxOffset);
    }

    // Kotak merah di Scene view, hanya untuk membantu tuning.
    private void OnDrawGizmosSelected()
    {
        float facing = movement != null ? movement.Facing : 1f;
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(HitboxCenter(facing), hitboxSize);
    }
}