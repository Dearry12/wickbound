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

    private static readonly Color ChaseColor = new Color(0.23f, 0.26f, 0.31f);
    private static readonly Color WarningColor = new Color(0.85f, 0.87f, 0.89f);
    private static readonly Color RecoverColor = new Color(0.42f, 0.48f, 0.55f);

    private State state;
    private float lungeSpeed;
    private float lockedTargetX;
    private bool targetLocked;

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

    protected override Color StateColor()
    {
        switch (state)
        {
            case State.Windup:
                // Perlahan memucat, lalu putih terang saat waktunya Dash.
                if (targetLocked) return Color.white;
                return Color.Lerp(ChaseColor, WarningColor, 0.6f * (1f - stateTimer / windupTime));
            case State.Lunge:
                return Color.white;
            case State.Recover:
                return RecoverColor;
            default:
                return ChaseColor;
        }
    }

    private void Chase(Vector2 toTarget)
    {
        float distance = Mathf.Abs(toTarget.x);
        bool sameHeight = Mathf.Abs(toTarget.y) <= maxHeightDifference;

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