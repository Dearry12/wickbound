using System;
using UnityEngine;

// Bawah + Dash di lantai: Kindler meleleh menjadi genangan lilin dan meluncur.
// Muat di celah rendah. Di dalam celah ia tetap meleleh sampai ada ruang untuk berdiri.
[RequireComponent(typeof(KindlerMovement), typeof(BoxCollider2D))]
public class KindlerMelt : MonoBehaviour, IKindlerMove
{
    [SerializeField] private TraversalTuning tuning;
    [SerializeField] private LayerMask groundLayer;

    // Didengarkan oleh gambar, suara, dan pelajaran.
    public event Action Started;
    public event Action Ended;

    // Berjarak sedikit dari dinding, supaya sentuhan tidak dihitung sebagai terhalang.
    private const float Skin = 0.04f;
    private const float GroundReach = 0.35f;
    private const float AirTime = 0.12f;

    private KindlerMovement movement;
    private KindlerStrike strike;
    private KindlerHealth health;
    private BoxCollider2D box;
    private Rigidbody2D body;
    private Vector2 fullSize;
    private Vector2 fullOffset;
    private float speed;
    private float direction;
    private float time;
    private float airTimer;
    private float nextMeltTime;

    public bool IsMelted { get; private set; }
    public bool IsSafe => IsMelted && time < tuning.meltSafeTime;
    public bool CanBegin => !IsMelted && Time.time >= nextMeltTime;

    private void Awake()
    {
        movement = GetComponent<KindlerMovement>();
        strike = GetComponent<KindlerStrike>();
        health = GetComponent<KindlerHealth>();
        box = GetComponent<BoxCollider2D>();
        body = GetComponent<Rigidbody2D>();
        fullSize = box.size;
        fullOffset = box.offset;
    }

    public void Begin()
    {
        IsMelted = true;
        time = 0f;
        airTimer = 0f;
        direction = movement.Facing;

        // Yang sudah lebih cepat tidak diperlambat.
        speed = Mathf.Max(tuning.meltStartSpeed, Mathf.Abs(body.linearVelocity.x));

        // Memendek dari atas: kakinya tetap di tempat yang sama.
        box.size = tuning.meltSize;
        box.offset = fullOffset + Vector2.down * ((fullSize.y - tuning.meltSize.y) * 0.5f);
        movement.TakeOver(this);
        Started?.Invoke();
    }

    public void Step(float step)
    {
        if (health.IsDying)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        time += step;
        bool canStand = HasRoom();

        if (canStand && movement.TryUseJump())
        {
            Finish(new Vector2(direction * speed, movement.JumpSpeed));
            return;
        }

        if (canStand && time >= tuning.meltTime)
        {
            Finish(new Vector2(direction * speed, body.linearVelocity.y));
            return;
        }

        Slide(step, canStand);
    }

    private void Slide(float step, bool canStand)
    {
        RaycastHit2D floor = Physics2D.Raycast(body.position + box.offset, Vector2.down, box.size.y * 0.5f + GroundReach, groundLayer);
        airTimer = floor ? 0f : airTimer + step;

        // Lepas dari tepi lantai: berdiri lagi di udara, kecepatannya dibawa.
        if (airTimer > AirTime && canStand)
        {
            Finish(new Vector2(direction * speed, body.linearVelocity.y));
            return;
        }

        // Tertahan di celah: pemain boleh berbalik arah.
        bool isStuck = time > tuning.meltTime;
        if (isStuck && KindlerInput.Move != 0f) direction = KindlerInput.Move;

        Vector2 along = floor ? new Vector2(floor.normal.y, -floor.normal.x) * direction : Vector2.right * direction;
        if (along.y < -0.05f) speed += tuning.meltSlopeGain * -along.y * step;
        else speed = Mathf.MoveTowards(speed, tuning.meltEndSpeed, (tuning.meltStartSpeed - tuning.meltEndSpeed) / tuning.meltTime * step);
        speed = Mathf.Clamp(speed, tuning.meltEndSpeed, tuning.meltMaxSpeed);

        bool rises = body.linearVelocity.y > 0.1f && !floor;
        if (floor && !rises)
        {
            body.gravityScale = 0f;
            body.linearVelocity = along * speed + Vector2.down * 1.5f; // tetap menempel di turunan
        }
        else
        {
            body.gravityScale = movement.FallGravity;
            body.linearVelocity = new Vector2(direction * speed, body.linearVelocity.y);
        }

        movement.Face(direction);
    }

    // Strike saat meleleh: berdiri lagi sambil menebas ke atas. Dipanggil KindlerStrike.
    public bool TryRisingStrike()
    {
        if (!IsMelted || !HasRoom()) return false;

        Finish(new Vector2(direction * speed * 0.5f, movement.SpeedForHeight(tuning.meltRiseHeight)));
        strike.StrikeRising();
        return true;
    }

    // Ruang untuk badan penuh. Pijakan satu arah tidak menghalangi.
    public bool HasRoom()
    {
        Vector2 center = body.position + fullOffset + Vector2.up * Skin;
        var size = new Vector2(fullSize.x - Skin * 2f, fullSize.y - Skin * 2f);

        foreach (Collider2D hit in Physics2D.OverlapBoxAll(center, size, 0f, groundLayer))
        {
            if (!hit.usedByEffector) return false;
        }

        return true;
    }

    public bool TryStop()
    {
        if (!HasRoom()) return false;

        Stop();
        return true;
    }

    public void Stop()
    {
        if (!IsMelted) return;

        IsMelted = false;
        nextMeltTime = Time.time + tuning.meltCooldown;
        box.size = fullSize;
        box.offset = fullOffset;
        Ended?.Invoke();
    }

    private void Finish(Vector2 velocity)
    {
        Stop();
        movement.Release(this, velocity);
    }
}
