using System;
using System.Collections.Generic;
using UnityEngine;

// Fuse Ride: menyentuh sumbu ledak saat Dash atau lewat Wickline mengubah Kindler menjadi api
// yang melesat di sepanjangnya. Lompat untuk lepas, tombol arah untuk memilih cabang.
[RequireComponent(typeof(KindlerMovement), typeof(BoxCollider2D))]
public class KindlerFuse : MonoBehaviour, IKindlerMove
{
    [SerializeField] private TraversalTuning tuning;
    [SerializeField] private LayerMask enemyLayer;

    // Didengarkan oleh gambar, suara, dan pelajaran.
    public event Action Started;
    public event Action Ended;

    private const float JunctionReach = 0.4f;
    private const float MaxLag = 1.2f; // tertinggal sejauh ini berarti terhalang dinding

    private KindlerMovement movement;
    private KindlerMelt melt;
    private BoxCollider2D box;
    private Rigidbody2D body;
    private Vector2 fullSize;
    private Vector2 fullOffset;
    private Fuse line;
    private float place;
    private float side; // 1 ke ujung, -1 ke pangkal
    private readonly HashSet<IStrikeTarget> burned = new HashSet<IStrikeTarget>();

    public bool IsRiding { get; private set; }
    public Vector2 Direction => line != null ? line.TangentAt(place) * side : Vector2.right;

    private void Awake()
    {
        movement = GetComponent<KindlerMovement>();
        melt = GetComponent<KindlerMelt>();
        box = GetComponent<BoxCollider2D>();
        body = GetComponent<Rigidbody2D>();
        fullSize = box.size;
        fullOffset = box.offset;
    }

    // Dipanggil KindlerMovement setiap langkah selama Dash.
    public bool TryCatch(Vector2 direction)
    {
        foreach (Fuse candidate in Fuse.All)
        {
            if (!candidate.IsReady) continue;

            Vector2 point = candidate.ClosestPoint(body.position, out _);
            if (Vector2.Distance(point, body.position) <= tuning.fuseCatch) return TryRide(candidate, point, direction);
        }

        return false;
    }

    public bool TryRide(Fuse newLine, Vector2 point, Vector2 direction)
    {
        if (!newLine.IsReady) return false;

        newLine.ClosestPoint(point, out float distance);
        bool wasRiding = IsRiding;
        if (wasRiding) line.EndRide();

        line = newLine;
        place = distance;
        side = Vector2.Dot(line.TangentAt(place), direction) >= 0f ? 1f : -1f;

        // Di ujungnya hanya ada satu arah.
        if (place < 0.3f) side = 1f;
        else if (place > line.Length - 0.3f) side = -1f;

        line.BeginRide(place);
        if (wasRiding) return true;

        IsRiding = true;
        burned.Clear();
        box.size = Vector2.one * tuning.fuseBodySize;
        box.offset = Vector2.zero;
        movement.TakeOver(this);
        Started?.Invoke();
        return true;
    }

    public void Step(float step)
    {
        bool canStand = melt.HasRoom();
        if (canStand && movement.TryUseJump())
        {
            Vector2 leap = Direction * tuning.fuseExitSpeed;
            Finish(new Vector2(leap.x, Mathf.Max(leap.y, 0f) * 0.5f + movement.JumpSpeed));
            return;
        }

        place += side * tuning.fuseSpeed * step;
        bool isAtEnd = place <= 0f || place >= line.Length;
        place = Mathf.Clamp(place, 0f, line.Length);
        line.BurnTo(place);

        Vector2 goal = line.PointAt(place);
        Vector2 toGoal = goal - body.position;
        body.gravityScale = 0f;
        body.linearVelocity = Vector2.ClampMagnitude(toGoal / step, tuning.fuseSpeed * 1.6f);
        if (Mathf.Abs(Direction.x) > 0.2f) movement.Face(Mathf.Sign(Direction.x));
        BurnEnemies();

        bool isBlocked = toGoal.magnitude > MaxLag;
        if (!isAtEnd && !isBlocked) return;
        if (!isBlocked && TryBranch(goal)) return;
        if (canStand) Finish(Direction * tuning.fuseExitSpeed);
    }

    // Di ujung sumbu: pindah ke sumbu lain yang bersentuhan, menurut arah yang ditekan.
    private bool TryBranch(Vector2 end)
    {
        Vector2 wanted = KindlerInput.Aim != Vector2.zero ? KindlerInput.Aim : Direction;
        Fuse best = null;
        float bestMatch = -0.7f;

        foreach (Fuse other in Fuse.All)
        {
            if (other == line || !other.IsReady) continue;

            Vector2 point = other.ClosestPoint(end, out float distance);
            if (Vector2.Distance(point, end) > JunctionReach) continue;

            Vector2 tangent = other.TangentAt(distance);
            float match = distance < 0.3f ? Vector2.Dot(tangent, wanted)
                : distance > other.Length - 0.3f ? Vector2.Dot(-tangent, wanted)
                : Mathf.Abs(Vector2.Dot(tangent, wanted));
            if (match <= bestMatch) continue;

            best = other;
            bestMatch = match;
        }

        return best != null && TryRide(best, end, wanted);
    }

    private void BurnEnemies()
    {
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(body.position, tuning.fuseHitRadius, enemyLayer))
        {
            if (hit.isTrigger || !hit.TryGetComponent(out IStrikeTarget target) || !burned.Add(target)) continue;
            target.TakeHit(tuning.fuseDamage, movement.Facing, 0.4f, false);
        }
    }

    private void Finish(Vector2 velocity)
    {
        Stop();
        movement.RestoreDash();
        movement.Release(this, velocity);
    }

    // Api murni tidak bisa dihentikan serangan.
    public bool TryStop() => false;

    public void Stop()
    {
        if (!IsRiding) return;

        IsRiding = false;
        line.EndRide();
        box.size = fullSize;
        box.offset = fullOffset;
        Ended?.Invoke();
    }
}
