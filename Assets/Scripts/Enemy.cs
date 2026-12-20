using UnityEngine;

// Dasar semua musuh: nyawa, kedipan, dorongan, kalah, dan muncul lagi.
// Musuh baru cukup mengisi Think() dan StateColor().
[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer), typeof(BoxCollider2D))]
public abstract class Enemy : MonoBehaviour, IStrikeTarget
{
    [Header("Target")]
    [SerializeField] protected KindlerHealth target;
    [SerializeField] protected LayerMask playerLayer;

    [Header("Nyawa")]
    [SerializeField] private int maxHealth = 6;
    [SerializeField] private float knockbackDuration = 0.15f;
    [SerializeField] private float flashDuration = 0.12f;
    [SerializeField] private float respawnTime = 1.5f;

    private static readonly Color BurstColor = new Color(0.96f, 0.60f, 0.14f);

    protected Rigidbody2D body;
    protected Vector2 startPosition;
    protected float stateTimer;

    private SpriteRenderer sprite;
    private BoxCollider2D box;
    private int health;
    private bool isDead;
    private float respawnTimer;
    private float knockbackTimer;
    private float knockbackSpeed;
    private float flashTimer;
    private Color flashColor;

    protected Vector2 TargetPosition => target.transform.position;

    protected virtual void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        box = GetComponent<BoxCollider2D>();
        startPosition = transform.position;
        health = maxHealth;
    }

    private void Update()
    {
        if (isDead)
        {
            respawnTimer -= Time.deltaTime;
            if (respawnTimer <= 0f) Revive();
            return;
        }

        flashTimer -= Time.deltaTime;
        sprite.color = flashTimer > 0f ? flashColor : StateColor();
    }

    private void FixedUpdate()
    {
        if (isDead || target == null) return;

        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.fixedDeltaTime;
            Push(knockbackSpeed);
            return;
        }

        stateTimer -= Time.fixedDeltaTime;
        Think();
    }

    public void TakeHit(int damage, float direction, float knockbackDistance, bool isBurst)
    {
        if (isDead) return;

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
        if (isBurst) OnBurst();
    }

    // Dipanggil setiap langkah fisika selama musuh hidup dan tidak terdorong.
    protected abstract void Think();

    protected abstract Color StateColor();

    protected abstract void OnBurst();

    protected abstract void OnRevive();

    protected virtual void Push(float speed)
    {
        body.linearVelocity = new Vector2(speed, body.linearVelocity.y);
    }

    protected void HitPlayer(float direction)
    {
        Bounds bounds = box.bounds;
        if (Physics2D.OverlapBox(bounds.center, bounds.size, 0f, playerLayer) == null) return;

        target.TryTakeHit(direction >= 0f ? 1f : -1f);
    }

    private void Die()
    {
        isDead = true;
        respawnTimer = respawnTime;
        knockbackTimer = 0f;
        sprite.enabled = false;
        body.simulated = false;
    }

    // Muncul lagi supaya latihan bisa diulang. Dihapus saat ruangan sungguhan dibuat.
    private void Revive()
    {
        isDead = false;
        health = maxHealth;
        flashTimer = 0f;
        transform.position = startPosition;
        body.simulated = true;
        body.linearVelocity = Vector2.zero;
        sprite.enabled = true;
        OnRevive();
    }
}
