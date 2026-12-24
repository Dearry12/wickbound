using UnityEngine;

// Musuh yang diam di tempat tinggi dan meludahkan gumpal abu ke posisi pemain.
// Hanya menembak ke bawah atau setinggi dirinya, jadi pemain yang memanjat di atasnya aman.
public class CinderSpitter : Enemy
{
    private enum State { Watch, Windup, Rest }

    [Header("Serangan")]
    [SerializeField] private CinderBlob blobPrefab;
    [SerializeField] private Vector2 mouth = new Vector2(0.6f, 0.4f); // ke arah hadapnya
    [SerializeField] private float sightRange = 9f;
    [SerializeField] private float maxAimUp = 1f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Waktu")]
    [SerializeField] private float windupTime = 0.60f;
    [SerializeField] private float signalTime = 0.15f;
    [SerializeField] private float restTime = 1.6f;

    private static readonly Color CalmColor = new Color(0.36f, 0.33f, 0.36f);
    private static readonly Color WarningColor = new Color(0.85f, 0.87f, 0.89f);
    private static readonly Color RestColor = new Color(0.42f, 0.48f, 0.55f);

    private State state;
    private bool targetLocked;
    private Vector2 lockedTarget;
    private CinderBlob blob;
    private bool hasSpat; // jeda setelah meludah, bukan setelah kena Burst

    // Lama gambar meludah dan pulih, sama dengan klipnya. Sisa jedanya diam.
    private const float SpitPose = 0.25f;
    private const float RecoverPose = 0.8f;

    private float RestAge => restTime - stateTimer;

    public override string Pose
    {
        get
        {
            if (state == State.Windup) return "windup";
            if (IsHurt) return "hurt";
            if (state == State.Rest && hasSpat)
            {
                if (RestAge < SpitPose) return "spit";
                if (RestAge < SpitPose + RecoverPose) return "recover";
            }

            return state == State.Watch && SeesPlayer() ? "alert" : "idle";
        }
    }

    public override float PoseProgress
    {
        get
        {
            switch (Pose)
            {
                case "windup": return Mathf.Clamp01(1f - stateTimer / windupTime);
                case "spit": return Mathf.Clamp01(RestAge / SpitPose);
                case "recover": return Mathf.Clamp01((RestAge - SpitPose) / RecoverPose);
                default: return -1f;
            }
        }
    }

    protected override Color PoseTint
    {
        get
        {
            if (state == State.Windup) return Danger(targetLocked ? 0.75f : 0.3f * PoseProgress);
            return state == State.Rest ? Open : Color.clear;
        }
    }

    // Berpijak di tempatnya, seberat apa pun pukulannya.
    protected override bool CanBeKnockedBack => false;

    private Vector2 Mouth => body.position + new Vector2(mouth.x * Facing, mouth.y);
    private Vector2 Aim => (lockedTarget - Mouth).normalized;

    protected override void Think()
    {
        body.linearVelocity = Vector2.zero;

        // Arah hadap terkunci bersama arah tembakannya.
        float side = TargetPosition.x - body.position.x;
        bool canTurn = state != State.Windup || !targetLocked;
        if (canTurn && Mathf.Abs(side) > 0.3f && Mathf.Abs(side) < sightRange) Facing = Mathf.Sign(side);

        switch (state)
        {
            case State.Watch:
                if (!SeesPlayer() || !TryClaimAttack()) break;

                targetLocked = false;
                Enter(State.Windup, windupTime);
                AnnounceTelegraph();
                break;

            case State.Windup:
                // Tanda putih terang: arah tembakannya dikunci.
                if (!targetLocked && stateTimer <= signalTime)
                {
                    targetLocked = true;
                    lockedTarget = TargetPosition;
                }

                if (stateTimer <= 0f) Spit();
                break;

            case State.Rest:
                if (stateTimer <= 0f) Enter(State.Watch, 0f);
                break;
        }
    }

    private void Spit()
    {
        blob = Instantiate(blobPrefab, Mouth, Quaternion.identity);
        blob.Launch(this, target, Aim);
        AnnounceAttack();
        ReleaseAttack();
        hasSpat = true;
        Enter(State.Rest, restTime);
    }

    private bool SeesPlayer()
    {
        Vector2 toTarget = TargetPosition - Mouth;
        if (toTarget.magnitude > sightRange || toTarget.y > maxAimUp) return false;

        // Pijakan satu arah tidak menghalangi pandangan, dinding dan lantai batu menghalangi.
        foreach (RaycastHit2D hit in Physics2D.LinecastAll(Mouth, TargetPosition, groundLayer))
        {
            if (!hit.collider.usedByEffector) return false;
        }

        return true;
    }

    // Flash Dash membaca gumpalannya, bukan badan Cinder Spitter.
    protected override bool Threatens(Bounds player, float seconds)
    {
        return blob != null && blob.IsHostile && Sweeps(blob.Bounds, blob.Velocity * seconds, player);
    }

    protected override void OnBurst()
    {
        ReleaseAttack();
        hasSpat = false;
        Enter(State.Rest, restTime);
    }

    protected override void OnRevive()
    {
        RemoveBlob();
        Enter(State.Watch, 0f);
    }

    protected override void OnDefeated()
    {
        RemoveBlob();
    }

    private void RemoveBlob()
    {
        if (blob != null) blob.Break();
    }

    private void Enter(State next, float duration)
    {
        state = next;
        stateTimer = duration;
    }

    protected override Color StateColor()
    {
        switch (state)
        {
            case State.Windup:
                if (targetLocked) return Color.white;
                return Color.Lerp(CalmColor, WarningColor, 0.6f * (1f - stateTimer / windupTime));
            case State.Rest:
                return RestColor;
            default:
                return CalmColor;
        }
    }
}
