using UnityEngine;

// Musuh yang diam di tempat tinggi dan meludahkan gumpal abu ke posisi pemain.
// Hanya menembak ke bawah atau setinggi dirinya, jadi pemain yang memanjat di atasnya aman.
public class CinderSpitter : Enemy
{
    private enum State { Watch, Windup, Rest }

    [Header("Serangan")]
    [SerializeField] private CinderBlob blobPrefab;
    [SerializeField] private Vector2 mouth = new Vector2(0f, 0.3f);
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

    // Berpijak di tempatnya, seberat apa pun pukulannya.
    protected override bool CanBeKnockedBack => false;

    private Vector2 Mouth => body.position + mouth;
    private Vector2 Aim => (lockedTarget - Mouth).normalized;

    protected override void Think()
    {
        body.linearVelocity = Vector2.zero;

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
