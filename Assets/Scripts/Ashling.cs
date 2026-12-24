using UnityEngine;

// Musuh darat. Menerjang ke posisi terakhir pemain, tepat di tempat bara tertinggal.
public class Ashling : Enemy
{
    private enum State { Chase, Windup, Lunge, Recover }

    [Header("Gerak")]
    [SerializeField] private float sightRange = 7f;
    [SerializeField] private float chaseSpeed = 2.5f;
    [SerializeField] private float lungeRange = 4.5f;
    [SerializeField] private float maxHeightDifference = 1.5f;

    [Header("Waktu")]
    [SerializeField] private float windupTime = 0.60f;
    [SerializeField] private float signalTime = 0.15f;
    [SerializeField] private float lungeTime = 0.35f;
    [SerializeField] private float recoverTime = 0.80f;

    private const float WalkingSpeed = 0.1f;

    private State state;
    private float stateDuration;
    private float lungeSpeed;
    private float lockedTargetX;
    private bool targetLocked;

    public override string Pose
    {
        get
        {
            switch (state)
            {
                case State.Windup: return "windup";
                case State.Lunge: return "lunge";
                case State.Recover: return IsKnockedBack ? "hurt" : "recover";
                default:
                    if (IsKnockedBack) return "hurt";
                    return Mathf.Abs(body.linearVelocity.x) > WalkingSpeed ? "walk" : "idle";
            }
        }
    }

    public override bool IsAttacking => state == State.Lunge;
    public override bool IsLight => true;

    public override float PoseProgress =>
        state == State.Chase || Pose == "hurt" ? -1f : Mathf.Clamp01(1f - stateTimer / stateDuration);

    protected override Color PoseTint
    {
        get
        {
            switch (state)
            {
                case State.Windup: return Danger(targetLocked ? 0.75f : 0.3f * PoseProgress);
                case State.Lunge: return Danger(0.45f);
                case State.Recover: return Open;
                default: return Color.clear;
            }
        }
    }

    protected override void Think()
    {
        Vector2 toTarget = TargetPosition - body.position;

        switch (state)
        {
            case State.Chase:
                Chase(toTarget);
                break;

            case State.Windup:
                SetHorizontalSpeed(0f);

                // Tanda putih terang: posisi pemain dikunci. Dash setelah ini meloloskan pemain,
                // dan bara tertinggal tepat di tempat Ashling akan berhenti.
                if (!targetLocked && stateTimer <= signalTime)
                {
                    targetLocked = true;
                    lockedTargetX = TargetPosition.x;
                }

                if (stateTimer <= 0f)
                {
                    float distance = Mathf.Clamp(lockedTargetX - body.position.x, -sightRange, sightRange);
                    lungeSpeed = distance / lungeTime;
                    if (distance != 0f) Facing = Mathf.Sign(distance);
                    Enter(State.Lunge, lungeTime);
                }
                break;

            case State.Lunge:
                SetHorizontalSpeed(lungeSpeed);
                HitPlayer(lungeSpeed);
                if (stateTimer <= 0f) Enter(State.Recover, recoverTime);
                break;

            case State.Recover:
                SetHorizontalSpeed(0f);
                if (stateTimer <= 0f) Enter(State.Chase, 0f);
                break;
        }
    }

    protected override bool Threatens(Bounds player, float seconds)
    {
        if (state == State.Lunge)
        {
            return Sweeps(BodyBounds, Vector2.right * (lungeSpeed * Mathf.Min(seconds, stateTimer)), player);
        }

        // Ancang-ancang yang hampir selesai: hitung terjangan yang akan datang.
        if (state != State.Windup || !targetLocked || stateTimer > seconds) return false;

        float speed = Mathf.Clamp(lockedTargetX - body.position.x, -sightRange, sightRange) / lungeTime;
        return Sweeps(BodyBounds, Vector2.right * (speed * (seconds - stateTimer)), player);
    }

    protected override void OnBurst()
    {
        Enter(State.Recover, recoverTime);
    }

    protected override void OnRevive()
    {
        Enter(State.Chase, 0f);
    }

    private void Chase(Vector2 toTarget)
    {
        float distance = Mathf.Abs(toTarget.x);
        bool sameHeight = Mathf.Abs(toTarget.y) <= maxHeightDifference;
        if (sameHeight && distance <= sightRange && distance > 0.1f) Facing = Mathf.Sign(toTarget.x);

        if (!sameHeight || distance > sightRange)
        {
            SetHorizontalSpeed(0f);
        }
        else if (distance <= lungeRange)
        {
            // Diam menunggu kalau musuh lain sedang menyerang.
            SetHorizontalSpeed(0f);
            if (!TryClaimAttack()) return;

            targetLocked = false;
            Enter(State.Windup, windupTime);
        }
        else
        {
            SetHorizontalSpeed(Mathf.Sign(toTarget.x) * chaseSpeed);
        }
    }

    private void Enter(State next, float duration)
    {
        if (next == State.Chase) ReleaseAttack();
        state = next;
        stateTimer = duration;
        stateDuration = duration;

        if (next == State.Windup) AnnounceTelegraph();
        if (next == State.Lunge) AnnounceAttack();
    }

    // Terpental tanpa bisa menyerang selama waktu ini.
    protected void Stagger(float duration)
    {
        Enter(State.Recover, duration);
    }

    private void SetHorizontalSpeed(float speed)
    {
        body.linearVelocity = new Vector2(speed, body.linearVelocity.y);
    }
}