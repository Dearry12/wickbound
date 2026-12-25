using System;
using System.Collections.Generic;
using UnityEngine;

// Dasar semua musuh: nyawa, kedipan, dorongan, kalah, dan muncul lagi.
// Musuh baru cukup mengisi Think(), lalu Pose dan PoseTint untuk gambarnya.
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

    // Soot: pukulan yang memantul berkedip gelap, tidak pernah putih, oranye, atau warna celah.
    private static readonly Color DeflectColor = new Color(0.08f, 0.08f, 0.11f);

    // Warna campuran untuk gambar musuh. Alpha adalah kekuatannya, bukan tembus pandang.
    private static readonly Color DangerTint = new Color(0.85f, 0.87f, 0.89f);
    private static readonly Color OpenTint = new Color(0.42f, 0.48f, 0.55f, 0.25f);

    // Lapisan lilin dari Wax Ladle.
    private static readonly Color WaxTint = new Color(0.96f, 0.72f, 0.38f, 0.35f);

    // Giliran menyerang: hanya satu musuh yang boleh bersiap menyerang pada satu waktu,
    // lalu ada jeda singkat sebelum musuh berikutnya boleh mulai.
    private const float AttackGap = 0.5f;

    // Turun satu anak tangga (2,5 unit) masih boleh, lebih dalam dari itu dianggap jurang.
    private const float MaxDrop = 3f;
    private static Enemy attacker;

    // Semua musuh di scene, untuk mencari serangan yang hampir mengenai pemain.
    private static readonly List<Enemy> all = new List<Enemy>();
    private static float nextAttackTime;

    protected Rigidbody2D body;
    protected Vector2 startPosition;
    protected float stateTimer;

    private SpriteRenderer sprite;
    private BoxCollider2D box;
    private int health;
    private bool isDead;
    private bool hasVisual;
    private float knockbackTimer;
    private float knockbackSpeed;
    private float flashTimer;
    private Color flashColor;
    private float coatTimer;
    private float slowTimer;
    private float slowScale = 1f;
    private float slowedSpeed;

    // Didengarkan oleh suara: mulai aba-aba, lalu mulai menyerang.
    public event Action Telegraphed;
    public event Action Attacked;

    // Kena pukul, termasuk pukulan terakhir. Didengarkan oleh suara.
    public event Action Damaged;

    // Pukulan tidak mempan. Didengarkan oleh suara.
    public event Action Deflected;

    // Pelindungnya pecah. Didengarkan oleh suara.
    public event Action ArmorBroken;

    // Didengarkan oleh simpanan dan suara.
    public event Action Defeated;

    // Dibaca oleh UI.
    public int Health => health;
    public int MaxHealth => maxHealth;
    public bool IsDefeated => isDead;

    // Dibaca oleh EnemyVisual: gerakan apa yang ditampilkan, sejauh mana (0 sampai 1), dan menghadap ke mana.
    // Kemajuan negatif berarti gerakannya diputar dengan waktunya sendiri.
    public virtual string Pose => "idle";
    public virtual float PoseProgress => -1f;
    public virtual bool PlaysDeath => true;

    // Sedang menerjang, menukik, atau menyapu. Dibaca oleh EnemyEffects.
    public virtual bool IsAttacking => false;
    public float Facing { get; protected set; } = -1f;

    // Warna yang dicampurkan ke gambarnya. Kedipan saat kena pukul selalu menang.
    protected virtual Color PoseTint => Color.clear;

    public Color FlashTint(float strength)
    {
        // Aba-aba serangan lebih penting daripada lapisan lilin.
        if (flashTimer <= 0f) return (coatTimer > 0f || slowTimer > 0f) && PoseTint.a <= 0f ? WaxTint : PoseTint;
        return new Color(flashColor.r, flashColor.g, flashColor.b, strength);
    }

    // Putih abu berarti bahaya: samar selama ancang-ancang, kuat saat posisi pemain sudah dikunci.
    protected static Color Danger(float strength) => new Color(DangerTint.r, DangerTint.g, DangerTint.b, strength);
    protected static Color Open => OpenTint;

    protected bool IsKnockedBack => knockbackTimer > 0f;
    protected bool IsHurt => flashTimer > 0f;

    protected Vector2 TargetPosition => target.transform.position;
    protected Bounds BodyBounds => box.bounds;

    // Boss tidak terdorong, dan tidak kembali setelah dikalahkan.
    protected virtual bool CanBeKnockedBack => true;
    protected virtual bool StaysDefeated => false;
    protected virtual bool CanBeSlowed => CanBeKnockedBack;

    // Cukup ringan untuk ditangkap Wickline.
    public virtual bool IsLight => false;
    public static IReadOnlyList<Enemy> All => all;

    // Boss bisa menolak pukulan tertentu, dan bisa punya fase berikutnya saat nyawanya habis.
    protected virtual bool CanBeHurtBy(bool isBurst, HitKind kind) => true;
    protected virtual bool TryStartNextPhase() => false;
    protected virtual int NextPhaseHealth => 1;

    // Apakah Burst ada gunanya sekarang. Dibaca BurstMarks.
    public virtual bool IsOpenToBurst => !isDead && CanBeHurtBy(true, HitKind.Strike);

    // Pukulan yang memecahkan pelindung tidak ikut melukai.
    protected virtual bool TryBreakArmor(bool isBurst, HitKind kind) => false;

    protected virtual void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        box = GetComponent<BoxCollider2D>();
        startPosition = transform.position;
        health = maxHealth;

        // Musuh yang sudah punya gambar tidak menampilkan kotaknya.
        hasVisual = GetComponentInChildren<EnemyVisual>() != null || GetComponentInChildren<EchoBody>() != null;
        sprite.enabled = !hasVisual;
    }

    private void OnEnable()
    {
        all.Add(this);
        if (target != null) target.WorldReset += Revive;
    }

    private void OnDisable()
    {
        all.Remove(this);
        if (target != null) target.WorldReset -= Revive;
        ReleaseAttack();
    }

    // Benar kalau ada serangan yang akan mengenai kotak pemain dalam waktu sesingkat ini.
    public static bool AnyThreatens(Bounds player, float seconds)
    {
        foreach (Enemy enemy in all)
        {
            if (!enemy.isDead && enemy.knockbackTimer <= 0f && enemy.Threatens(player, seconds)) return true;
        }

        return false;
    }

    // Ada musuh hidup di sekitar titik ini.
    public static bool AnyNear(Vector2 point, Vector2 range)
    {
        foreach (Enemy enemy in all)
        {
            Vector2 offset = (Vector2)enemy.transform.position - point;
            if (!enemy.isDead && Mathf.Abs(offset.x) < range.x && Mathf.Abs(offset.y) < range.y) return true;
        }

        return false;
    }

    // Berdiri di genangan lilin: langkahnya berat. Serangannya tetap sama cepat, supaya aba-abanya bisa dipercaya.
    public void Slow(float scale, float seconds)
    {
        if (!CanBeSlowed) return;

        slowScale = scale;
        slowTimer = seconds;
    }

    private void DragFeet()
    {
        float speed = body.linearVelocity.x;
        bool isNew = !Mathf.Approximately(speed, slowedSpeed); // tidak diperlambat dua kali
        if (slowTimer <= 0f || IsStriking || !isNew) return;

        slowedSpeed = speed * slowScale;
        body.linearVelocity = new Vector2(slowedSpeed, body.linearVelocity.y);
    }

    public void Coat(float seconds)
    {
        coatTimer = seconds;
    }

    // Musuh hidup yang paling dekat. Yang ada di daftar pengecualian hanya dipilih kalau tidak ada yang lain.
    public static Enemy FindNearest(Vector2 point, float radius, List<Enemy> except)
    {
        Enemy nearest = null;
        float nearestDistance = float.PositiveInfinity;

        foreach (Enemy enemy in all)
        {
            float distance = Vector2.Distance(enemy.transform.position, point);
            if (enemy.isDead || distance > radius) continue;

            if (except.Contains(enemy)) distance += radius;
            if (distance >= nearestDistance) continue;

            nearest = enemy;
            nearestDistance = distance;
        }

        return nearest;
    }

    // Musuh berlapis lilin yang badannya paling dekat dengan titik ini, atau null.
    public static Enemy FindCoated(Vector2 point, float radius)
    {
        Enemy nearest = null;
        float nearestDistance = radius;

        foreach (Enemy enemy in all)
        {
            if (enemy.isDead || enemy.coatTimer <= 0f) continue;

            float distance = Vector2.Distance(enemy.box.ClosestPoint(point), point);
            if (distance > nearestDistance) continue;

            nearest = enemy;
            nearestDistance = distance;
        }

        return nearest;
    }

    // Ada musuh yang sedang ancang-ancang atau menyerang.
    public static bool AnyStriking
    {
        get
        {
            foreach (Enemy enemy in all)
            {
                if (!enemy.isDead && enemy.IsStriking) return true;
            }

            return false;
        }
    }

    protected virtual bool IsStriking => attacker == this || IsAttacking;

    protected virtual bool Threatens(Bounds player, float seconds) => false;

    // Apakah kotak serangan menyentuh pemain kalau bergerak sejauh ini?
    protected static bool Sweeps(Bounds attack, Vector2 movement, Bounds player)
    {
        const int Steps = 8;
        Vector3 start = attack.center;

        for (int i = 0; i <= Steps; i++)
        {
            attack.center = start + (Vector3)(movement * i / Steps);
            bool overlaps = attack.min.x <= player.max.x && attack.max.x >= player.min.x
                && attack.min.y <= player.max.y && attack.max.y >= player.min.y;
            if (overlaps) return true;
        }

        return false;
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
        flashTimer -= Time.deltaTime;
        coatTimer -= Time.deltaTime;
        slowTimer -= Time.deltaTime;
        if (isDead) return;

        if (!hasVisual) sprite.color = flashTimer > 0f ? flashColor : StateColor();
    }

    private void FixedUpdate()
    {
        if (isDead || target == null) return;

        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.fixedDeltaTime;
            Push(CanSlide(knockbackSpeed * Time.fixedDeltaTime) ? knockbackSpeed : 0f);
            return;
        }

        stateTimer -= Time.fixedDeltaTime;
        Think();
        DragFeet();
    }

    public bool TakeHit(int damage, float direction, float knockbackDistance, bool isBurst, HitKind kind = HitKind.Strike)
    {
        if (isDead) return true;

        if (TryBreakArmor(isBurst, kind))
        {
            flashColor = Color.white;
            flashTimer = flashDuration;
            StartKnockback(direction, knockbackDistance);
            ArmorBroken?.Invoke();
            return true;
        }

        if (!CanBeHurtBy(isBurst, kind))
        {
            flashColor = DeflectColor;
            flashTimer = flashDuration;
            OnDeflected(direction, isBurst);
            Deflected?.Invoke();
            return false;
        }

        health -= damage;
        flashColor = isBurst ? BurstColor : Color.white;
        flashTimer = flashDuration;
        Damaged?.Invoke();

        if (health <= 0 && TryStartNextPhase())
        {
            health = NextPhaseHealth;
            return true;
        }

        if (health <= 0)
        {
            Die();
            Defeated?.Invoke();
            return true;
        }

        StartKnockback(direction, knockbackDistance);

        // Hanya Burst yang cukup kuat untuk membatalkan serangan musuh.
        if (isBurst) OnBurst();
        return true;
    }

    // Terluka oleh hal lain selain pukulan, misalnya cahaya pelita. Tidak pernah menghabisinya.
    protected void Wither(int damage)
    {
        health = Mathf.Max(health - damage, 1);
        flashColor = BurstColor;
        flashTimer = flashDuration;
        Damaged?.Invoke();
    }

    protected void SetHealth(int value)
    {
        health = value;
    }

    private void StartKnockback(float direction, float distance)
    {
        if (!CanBeKnockedBack) return;

        knockbackSpeed = direction * distance / knockbackDuration;
        knockbackTimer = knockbackDuration;
    }

    // Dipanggil setiap langkah fisika selama musuh hidup dan tidak terdorong.
    protected abstract void Think();

    // Warna kotak, hanya untuk musuh yang belum punya gambar.
    protected virtual Color StateColor() => Color.white;

    protected abstract void OnBurst();

    protected abstract void OnRevive();

    protected virtual void OnDeflected(float direction, bool isBurst) { }

    protected virtual void Push(float speed)
    {
        body.linearVelocity = new Vector2(speed, body.linearVelocity.y);
    }

    // Dorongan berhenti di dinding dan di tepi jurang, jadi musuh tidak terlempar keluar arena.
    private bool CanSlide(float distance)
    {
        int ground = LayerMask.GetMask("Ground");
        Bounds bounds = box.bounds;
        float side = Mathf.Sign(distance);

        // Sedikit lebih pendek dari badannya, supaya lantai tidak dianggap dinding.
        var size = new Vector2(bounds.size.x, bounds.size.y - 0.2f);
        if (Physics2D.BoxCast(bounds.center, size, 0f, Vector2.right * side, Mathf.Abs(distance) + 0.05f, ground)) return false;
        if (body.gravityScale <= 0f) return true; // Yang terbang tidak bisa jatuh.

        var front = new Vector2(bounds.center.x + distance, bounds.min.y + 0.1f);
        return Physics2D.Raycast(front, Vector2.down, MaxDrop, ground);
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
        coatTimer = 0f;
        slowTimer = 0f;
        knockbackTimer = 0f;
        transform.position = startPosition;
        body.simulated = true;
        body.linearVelocity = Vector2.zero;
        sprite.enabled = !hasVisual;
        OnRevive();
    }
}