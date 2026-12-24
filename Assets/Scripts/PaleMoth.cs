using UnityEngine;

// Ngengat abu yang mengejar cahaya. Bara lebih menarik daripada pemain,
// dan pemain yang hampir padam tidak terlihat olehnya.
public class PaleMoth : Enemy
{
    private enum State { Wander, SeekEmber, Perch, Hover, Windup, Dive, Recover }

    [Header("Gerak")]
    [SerializeField] private float sightRange = 9f;
    [SerializeField] private float emberSpeed = 7f;
    [SerializeField] private float hoverSpeed = 4.5f;
    [SerializeField] private float wanderSpeed = 1.5f;
    [SerializeField] private Vector2 hoverOffset = new Vector2(2.5f, 2.6f);

    [Header("Waktu")]
    [SerializeField] private float eatTime = 1f;
    [SerializeField] private float maxHoverTime = 2f;
    [SerializeField] private float windupTime = 0.50f;
    [SerializeField] private float signalTime = 0.15f;
    [SerializeField] private float diveTime = 0.35f;
    [SerializeField] private float recoverTime = 0.80f;

    private const float ArriveDistance = 0.3f;

    private static readonly Color CalmColor = new Color(0.50f, 0.47f, 0.43f);
    private static readonly Color WarningColor = new Color(0.85f, 0.87f, 0.89f);
    private static readonly Color RecoverColor = new Color(0.42f, 0.48f, 0.55f);

    private State state;
    private KindlerWick wick;
    private Ember lure;
    private Vector2 lockedTarget;
    private bool targetLocked;
    private Vector2 diveVelocity;

    protected override void Awake()
    {
        base.Awake();
        if (target != null) wick = target.GetComponent<KindlerWick>();
    }

    protected override void Think()
    {
        switch (state)
        {
            case State.Wander:
                Wander();
                break;

            case State.SeekEmber:
                if (lure == null)
                {
                    Enter(State.Wander, 0f);
                }
                else if (FlyTo(lure.transform.position, emberSpeed))
                {
                    Enter(State.Perch, eatTime);
                }
                break;

            case State.Perch:
                body.linearVelocity = Vector2.zero;
                if (lure == null)
                {
                    Enter(State.Wander, 0f);
                }
                else if (stateTimer <= 0f)
                {
                    lure.Extinguish(); // Baranya habis dimakan: pemain terlalu lama.
                    Enter(State.Wander, 0f);
                }
                break;

            case State.Hover:
                Hover();
                break;

            case State.Windup:
                Windup();
                break;

            case State.Dive:
                body.linearVelocity = diveVelocity;
                HitPlayer(diveVelocity.x);
                if (stateTimer <= 0f) Enter(State.Recover, recoverTime);
                break;

            case State.Recover:
                body.linearVelocity = Vector2.zero;
                if (stateTimer <= 0f) Enter(State.Wander, 0f);
                break;
        }
    }

    protected override bool Threatens(Bounds player, float seconds)
    {
        if (state == State.Dive) return Sweeps(BodyBounds, diveVelocity * Mathf.Min(seconds, stateTimer), player);
        if (state != State.Windup || !targetLocked || stateTimer > seconds) return false;

        Vector2 velocity = (lockedTarget - body.position) / diveTime;
        return Sweeps(BodyBounds, velocity * (seconds - stateTimer), player);
    }

    protected override void OnBurst()
    {
        Enter(State.Recover, recoverTime);
    }

    protected override void OnRevive()
    {
        lure = null;
        Enter(State.Wander, 0f);
    }

    // Terbang tidak punya gravitasi, jadi dorongan hanya mendatar.
    protected override void Push(float speed)
    {
        body.linearVelocity = new Vector2(speed, 0f);
    }

    protected override Color StateColor()
    {
        switch (state)
        {
            case State.Windup:
                if (targetLocked) return Color.white;
                return Color.Lerp(CalmColor, WarningColor, 0.6f * (1f - stateTimer / windupTime));
            case State.Dive:
                return Color.white;
            case State.Recover:
                return RecoverColor;
            default:
                return CalmColor;
        }
    }

    private void Wander()
    {
        if (NoticeEmber()) return;

        if (SeesPlayer())
        {
            Enter(State.Hover, maxHoverTime);
            return;
        }

        // Melayang pelan di sekitar tempat asalnya.
        var drift = new Vector2(Mathf.Sin(Time.time * 0.7f) * 2f, Mathf.Sin(Time.time * 1.3f) * 0.6f);
        FlyTo(startPosition + drift, wanderSpeed);
    }

    private void Hover()
    {
        if (NoticeEmber()) return;

        if (!SeesPlayer())
        {
            Enter(State.Wander, 0f);
            return;
        }

        float side = body.position.x >= TargetPosition.x ? 1f : -1f;
        Vector2 perch = TargetPosition + new Vector2(side * hoverOffset.x, hoverOffset.y);

        // Batas waktu mencegahnya menunggu selamanya kalau posisinya terhalang dinding.
        // Tetap melayang menunggu kalau musuh lain sedang menyerang.
        if ((FlyTo(perch, hoverSpeed) || stateTimer <= 0f) && TryClaimAttack())
        {
            targetLocked = false;
            Enter(State.Windup, windupTime);
        }
    }

    private void Windup()
    {
        body.linearVelocity = Vector2.zero;

        // Sebelum tanda putih, bara masih bisa mengalihkan perhatiannya.
        if (!targetLocked && NoticeEmber()) return;

        if (!targetLocked && stateTimer <= signalTime)
        {
            targetLocked = true;
            lockedTarget = TargetPosition;
        }

        if (stateTimer <= 0f)
        {
            diveVelocity = (lockedTarget - body.position) / diveTime;
            Enter(State.Dive, diveTime);
        }
    }

    private bool NoticeEmber()
    {
        lure = Ember.FindNearest(body.position, sightRange);
        if (lure == null) return false;

        Enter(State.SeekEmber, 0f);
        return true;
    }

    private bool SeesPlayer()
    {
        bool hidden = wick != null && wick.Model.State == WickState.Fading;
        return !hidden && Vector2.Distance(body.position, TargetPosition) <= sightRange;
    }

    // Mengembalikan true kalau sudah sampai.
    private bool FlyTo(Vector2 goal, float speed)
    {
        Vector2 offset = goal - body.position;
        if (offset.magnitude <= ArriveDistance)
        {
            body.linearVelocity = Vector2.zero;
            return true;
        }

        body.linearVelocity = offset.normalized * speed;
        return false;
    }

    private void Enter(State next, float duration)
    {
        bool attacking = next == State.Windup || next == State.Dive || next == State.Recover;
        if (!attacking) ReleaseAttack();
        state = next;
        stateTimer = duration;

        if (next == State.Windup) AnnounceTelegraph();
        if (next == State.Dive) AnnounceAttack();
    }
}