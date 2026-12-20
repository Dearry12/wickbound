using UnityEngine;

// Musuh pertama. Menerjang ke posisi terakhir pemain, tepat di tempat bara tertinggal.
[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer), typeof(BoxCollider2D))]
public class Ashling : MonoBehaviour, IStrikeTarget
{
    private enum State { Chase, Windup, Lunge, Recover, Dead }

    [Header("Target")]
    [SerializeField] private KindlerHealth target;
    [SerializeField] private LayerMask playerLayer;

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
    [SerializeField] private float respawnTime = 1.5f;

    [Header("Nyawa")]
    [SerializeField] private int maxHealth = 6;
    [SerializeField] private float knockbackDuration = 0.15f;
    [SerializeField] private float flashDuration = 0.12f;

    private static readonly Color ChaseColor = new Color(0.23f, 0.26f, 0.31f);
    private static readonly Color WarningColor = new Color(0.85f, 0.87f, 0.89f);
    private static readonly Color RecoverColor = new Color(0.42f, 0.48f, 0.55f);
    private static readonly Color BurstColor = new Color(0.96f, 0.60f, 0.14f);

    private Rigidbody2D body;
    private SpriteRenderer sprite;
    private BoxCollider2D box;
    private Vector2 startPosition;
    private State state;
    private float stateTimer;
    private float lungeSpeed;
    private float lockedTargetX;
    private bool targetLocked;
    private int health;
    private float knockbackTimer;
    private float knockbackSpeed;
    private float flashTimer;
    private Color flashColor;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        box = GetComponent<BoxCollider2D>();
        startPosition = body.position;
        health = maxHealth;
    }

    private void Update()
    {
        flashTimer -= Time.deltaTime;
        sprite.color = flashTimer > 0f ? flashColor : StateColor();

        if (state != State.Dead) return;

        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f) Revive();
    }

    private void FixedUpdate()
    {
        if (state == State.Dead || target == null) return;

        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.fixedDeltaTime;
            SetHorizontalSpeed(knockbackSpeed);
            return;
        }

        stateTimer -= Time.fixedDeltaTime;
        Vector2 toTarget = (Vector2)target.transform.position - body.position;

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
                    lockedTargetX = target.transform.position.x;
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
                HitPlayer();
                if (stateTimer <= 0f) Enter(State.Recover, recoverTime);
                break;

            case State.Recover:
                SetHorizontalSpeed(0f);
                if (stateTimer <= 0f) Enter(State.Chase, 0f);
                break;
        }
    }

    public void TakeHit(int damage, float direction, float knockbackDistance, bool isBurst)
    {
        if (state == State.Dead) return;

        health -= damage;
        flashColor = isBurst ? BurstColor : Color.white;
        flashTimer = flashDuration;

        if (health <= 0)
        {
            Die();
            return;
        }

        knockbackSpeed = direction * knockbackDistance / knockbackDuration;
        knockbackTimer = knockbackDuration;

        // Hanya Burst yang cukup kuat untuk membatalkan serangan musuh.
        if (isBurst) Enter(State.Recover, recoverTime);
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
            SetHorizontalSpeed(0f);
            targetLocked = false;
            Enter(State.Windup, windupTime);
        }
        else
        {
            SetHorizontalSpeed(Mathf.Sign(toTarget.x) * chaseSpeed);
        }
    }

    private void HitPlayer()
    {
        Bounds bounds = box.bounds;
        if (Physics2D.OverlapBox(bounds.center, bounds.size, 0f, playerLayer) == null) return;

        float direction = lungeSpeed >= 0f ? 1f : -1f;
        target.TryTakeHit(direction);
    }

    private void Die()
    {
        state = State.Dead;
        stateTimer = respawnTime;
        knockbackTimer = 0f;
        sprite.enabled = false;
        body.simulated = false;
    }

    // Muncul lagi supaya latihan bisa diulang. Dihapus saat ruangan sungguhan dibuat.
    private void Revive()
    {
        health = maxHealth;
        transform.position = startPosition;
        body.simulated = true;
        body.linearVelocity = Vector2.zero;
        sprite.enabled = true;
        Enter(State.Chase, 0f);
    }

    private void Enter(State next, float duration)
    {
        state = next;
        stateTimer = duration;
    }

    private void SetHorizontalSpeed(float speed)
    {
        body.linearVelocity = new Vector2(speed, body.linearVelocity.y);
    }

    private Color StateColor()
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
}