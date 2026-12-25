using UnityEngine;

// Ember Shot: bara yang dipukul melesat lurus, lalu meledak di sasaran pertama yang disentuhnya.
// Tanpa sasaran, ia berhenti di dinding atau di ujung jaraknya dan menjadi bara biasa lagi.
[RequireComponent(typeof(Ember))]
public class EmberShot : MonoBehaviour
{
    private const float WallGap = 0.25f;

    private Ember ember;
    private Ignition ignition;
    private CombatTuning tuning;
    private LayerMask enemyLayer;
    private LayerMask groundLayer;
    private Vector2 direction;
    private float facing;
    private float left; // jarak yang tersisa
    private EffectSprite trail;

    public Vector2 Direction => direction;

    public void Begin(Ignition source, CombatTuning newTuning, Vector2 newDirection, float newFacing, LayerMask enemies, LayerMask ground)
    {
        ember = GetComponent<Ember>();
        ignition = source;
        tuning = newTuning;
        direction = newDirection;
        facing = newFacing;
        enemyLayer = enemies;
        groundLayer = ground;
        left = tuning.shotDistance;
        ember.IsFlying = true;
        ember.Carry(transform.position);
        trail = EffectPlayer.Play("ember_throw", transform.position, facing, transform, Mathf.Atan2(direction.y, direction.x * facing) * Mathf.Rad2Deg * facing);
    }

    // Juga saat baranya meledak atau padam di air.
    private void OnDestroy()
    {
        if (trail != null) trail.Stop();
    }

    private void FixedUpdate()
    {
        Vector2 from = transform.position;
        float step = Mathf.Min(tuning.shotSpeed * Time.fixedDeltaTime, left);

        // Seluruh lintasan langkah ini diperiksa, supaya sasaran tipis tidak terlewat.
        foreach (RaycastHit2D hit in Physics2D.CircleCastAll(from, tuning.shotRadius, direction, step, enemyLayer))
        {
            if (!Ignition.CanBurst(hit.collider)) continue;

            ember.Carry(hit.distance > 0f ? hit.centroid : from);
            ignition.ExplodeShot(ember, hit.collider.GetComponent<IStrikeTarget>(), facing);
            return;
        }

        RaycastHit2D wall = Physics2D.Raycast(from, direction, step + WallGap, groundLayer);
        bool isBlocked = wall && !wall.collider.usedByEffector && !wall.collider.TryGetComponent(out Door _);
        if (isBlocked) step = Mathf.Max(0f, wall.distance - WallGap);

        left -= step;
        ember.Carry(from + direction * step);
        if (isBlocked || left <= 0f) Land();
    }

    private void Land()
    {
        ember.IsFlying = false;
        ember.DropFlame();
        Destroy(this);
        enabled = false;
    }
}
