using System;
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

    private static readonly Color BurstColor = new Color(0.96f, 0.60f, 0.14f);

    // Giliran menyerang: hanya satu musuh yang boleh bersiap menyerang pada satu waktu,
    // lalu ada jeda singkat sebelum musuh berikutnya boleh mulai.
    private const float AttackGap = 0.5f;
    private static Enemy attacker;
    private static float nextAttackTime;

    protected Rigidbody2D body;
    protected Vector2 startPosition;
    protected float stateTimer;

    private SpriteRenderer sprite;
    private BoxCollider2D box;
    private int health;
    private bool isDead;
    private float knockbackTimer;
    private float knockbackSpeed;
    private float flashTimer;
    private Color flashColor;

    // Didengarkan oleh suara: mulai aba-aba, lalu mulai menyerang.
    public event Action Telegraphed;
    public event Action Attacked;

    // Kena pukul, termasuk pukulan terakhir. Didengarkan oleh suara.
    public event Action Damaged;

    // Didengarkan oleh simpanan dan suara.
    public event Action Defeated;

    // Dibaca oleh UI.
    public int Health => health;
    public int MaxHealth => maxHealth;
    public bool IsDefeated => isDead;

    protected Vector2 TargetPosition => target.transform.position;
    protected Bounds BodyBounds => box.bounds;

    // Boss tidak terdorong, dan tidak kembali setelah dikalahkan.
    protected virtual bool CanBeKnockedBack => true;
    protected virtual bool StaysDefeated => false;

    protected virtual void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        box = GetComponent<BoxCollider2D>();
        startPosition = transform.position;
        health = maxHealth;
    }

    private void OnEnable()
    {
        if (target != null) target.WorldReset += Revive;
    }

    private void OnDisable()
    {
        if (target != null) target.WorldReset -= Revive;
        ReleaseAttack();
    }

    // Minta giliran sebelum mulai ancang-ancang. False berarti tunggu dulu.
    protected bool TryClaimAttack()
    {
        if (attacker == this) return true;
        if (attacker != null || Time.time < nextAttackTime) return false;

        attacker = this;
        return true;
    }

    // Lepaskan giliran setelah serangan selesai, dibatalkan, atau musuh kalah.
    protected void ReleaseAttack()
    {
        if (attacker != this) return;

        attacker = null;
        nextAttackTime = Time.time + AttackGap;
    }

    // Event hanya bisa dipicu dari kelas ini, jadi turunan memanggilnya lewat sini.
    protected void AnnounceTelegraph() => Telegraphed?.Invoke();
    protected void AnnounceAttack() => Attacked?.Invoke();

    private void Update()
    {
        if (isDead) return;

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
        Damaged?.Invoke();

        if (health <= 0)
        {
            Die();
            Defeated?.Invoke();
            return;
        }

        if (CanBeKnockedBack)
        {
            knockbackSpeed = direction * knockbackDistance / knockbackDuration;
            knockbackTimer = knockbackDuration;
        }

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
        HitPlayerInArea(box.bounds.center, box.bounds.size, direction);
    }

    // Untuk serangan yang tidak memakai tubuh musuh, seperti tudung The Snuffer.
    protected void HitPlayerInArea(Vector2 center, Vector2 size, float direction)
    {
        if (Physics2D.OverlapBox(center, size, 0f, playerLayer) == null) return;

        target.TryTakeHit(direction >= 0f ? 1f : -1f);
    }

    // Sudah dikalahkan di permainan sebelumnya. Untuk boss yang tidak muncul lagi.
    public void RestoreDefeated()
    {
        health = 0;
        Die();
    }

    private void Die()
    {
        isDead = true;
        knockbackTimer = 0f;
        sprite.enabled = false;
        body.simulated = false;
        ReleaseAttack();
        OnDefeated();
    }

    protected virtual void OnDefeated() { }

    // Kembali ke keadaan awal setiap kali Kindler beristirahat atau terbentuk lagi.
    private void Revive()
    {
        if (isDead && StaysDefeated) return;

        ReleaseAttack();
        isDead = false;
        health = maxHealth;
        flashTimer = 0f;
        knockbackTimer = 0f;
        transform.position = startPosition;
        body.simulated = true;
        body.linearVelocity = Vector2.zero;
        sprite.enabled = true;
        OnRevive();
    }
}