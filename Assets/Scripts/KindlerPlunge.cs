using System;
using UnityEngine;

// Bawah + Strike di udara: Kindler menghunjam, lalu memantul dari musuh atau dari baranya sendiri.
[RequireComponent(typeof(KindlerMovement), typeof(KindlerWick))]
public class KindlerPlunge : MonoBehaviour
{
    [SerializeField] private CombatTuning tuning;
    [SerializeField] private LayerMask enemyLayer;

    // Didengarkan oleh efek dan suara.
    public event Action Started;
    public event Action<Vector2> Bounced;
    public event Action<Vector2> EmberHopped;

    private KindlerMovement movement;
    private KindlerWick wick;
    private Collider2D box;
    private float nextPlungeTime;

    // Kaki boleh masuk sedalam ini ke kepala musuh dan tetap dihitung datang dari atas.
    private const float HeadDepth = 0.8f;

    private Vector2 Feet => new Vector2(box.bounds.center.x, box.bounds.min.y);

    private void Awake()
    {
        movement = GetComponent<KindlerMovement>();
        wick = GetComponent<KindlerWick>();
        box = GetComponent<Collider2D>();
    }

    public void Begin()
    {
        if (Time.time < nextPlungeTime) return;

        movement.Plunge(tuning.plungeSpeed, tuning.plungeControl);
        Started?.Invoke();
    }

    private void FixedUpdate()
    {
        if (!movement.IsPlunging) return;
        if (HitEnemy()) return;

        // Musuh didahulukan. Bara hanya jadi pijakan kalau tidak ada musuh di bawah kaki.
        Ember ember = Ember.FindNearest(Feet, tuning.emberHopReach);
        if (ember == null) return;

        Vector2 position = ember.transform.position;
        ember.Extinguish();
        Bounce(tuning.emberHopHeight);
        EmberHopped?.Invoke(position);
    }

    private void Bounce(float height)
    {
        nextPlungeTime = Time.time + tuning.plungeCooldown;
        movement.Bounce(height);
    }

    private bool HitEnemy()
    {
        Vector2 center = Feet + Vector2.down * (tuning.plungeHitbox.y * 0.5f);
        bool hitSomething = false;

        foreach (Collider2D hit in Physics2D.OverlapBoxAll(center, tuning.plungeHitbox, 0f, enemyLayer))
        {
            if (!hit.TryGetComponent(out IStrikeTarget target)) continue;
            if (Feet.y < hit.bounds.max.y - HeadDepth) continue; // Hanya kena kalau datang dari atas.

            target.TakeHit(tuning.plungeDamage, movement.Facing, tuning.strikeKnockback, false, HitKind.Plunge);
            hitSomething = true;
        }

        if (!hitSomething) return false;

        wick.Model.GainStrike();
        Bounce(tuning.plungeBounce);
        if (CombatFeel.Instance != null) CombatFeel.Instance.PlayStrike();
        Bounced?.Invoke(Feet);
        return true;
    }
}
