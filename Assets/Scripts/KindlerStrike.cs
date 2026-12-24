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

    [Header("Tampilan sementara")]
    [SerializeField] private float slashDuration = 0.08f;
    [SerializeField] private Color strikeColor = new Color(1f, 0.95f, 0.77f);
    [SerializeField] private Color burstColor = new Color(0.96f, 0.60f, 0.14f);

    [Header("Ignition Burst")]
    [SerializeField] private float igniteRadius = 1.5f;
    [SerializeField] private int burstDamage = 4;
    [SerializeField] private float burstKnockback = 3f;

    // Diumumkan setiap Strike, untuk animasi. true kalau mengenai sesuatu.
    public event Action<bool> Struck;

    private KindlerMovement movement;
    private KindlerHealth health;
    private KindlerWick wick;
    private float nextStrikeTime;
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

            Ember ember = Ember.FindNearest(hit.transform.position, igniteRadius);

            if (ember != null)
            {
                burst = true;
                ember.Extinguish();
                target.TakeHit(burstDamage, movement.Facing, burstKnockback, true);
            }
            else
            {
                target.TakeHit(strikeDamage, movement.Facing, strikeKnockback, false);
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

    // Menampilkan jangkauan pukulan. Nanti diganti animasi sungguhan.
    private void ShowSlash(bool burst)
    {
        slash.transform.position = HitboxCenter(movement.Facing);
        slash.color = burst ? burstColor : strikeColor;
        slash.enabled = true;
        slashTimer = slashDuration;
    }

    private SpriteRenderer CreateSlash()
    {
        var renderer = new GameObject("Slash").AddComponent<SpriteRenderer>();
        renderer.sprite = GetComponent<SpriteRenderer>().sprite;
        renderer.transform.localScale = new Vector3(hitboxSize.x, hitboxSize.y, 1f);
        renderer.sortingOrder = 1;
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