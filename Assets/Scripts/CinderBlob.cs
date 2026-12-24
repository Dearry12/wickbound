using System;
using UnityEngine;

// Gumpal abu dari Cinder Spitter. Strike memantulkannya kembali ke arah peludahnya.
[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(SpriteRenderer))]
public class CinderBlob : MonoBehaviour, IStrikeTarget
{
    [SerializeField] private float speed = 5f;
    [SerializeField] private float returnSpeed = 10f;
    [SerializeField] private int returnDamage = 3;
    [SerializeField] private float lifetime = 4f;
    [SerializeField] private float emberSnuffRadius = 0.6f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private LayerMask playerLayer;
    [SerializeField] private LayerMask enemyLayer;

    // Dipantulkan oleh Strike. Milik semua gumpalan, karena masing-masing hanya hidup sebentar.
    public static event Action Returned;

    // Ash White selama berbahaya, oranye setelah menjadi milik Kindler.
    [SerializeField] private Color returnedColor = new Color(0.96f, 0.60f, 0.14f);

    public bool IsHostile { get; private set; } = true;
    public Vector2 Velocity => body.linearVelocity;
    public Bounds Bounds => circle.bounds;

    private Rigidbody2D body;
    private CircleCollider2D circle;
    private CinderSpitter owner;
    private KindlerHealth target;
    private Collider2D perch; // pijakan peludahnya, ditembus saat keluar
    private float age;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        circle = GetComponent<CircleCollider2D>();
    }

    public void Launch(CinderSpitter newOwner, KindlerHealth newTarget, Vector2 direction)
    {
        owner = newOwner;
        target = newTarget;
        Collider2D below = Physics2D.Raycast(transform.position, Vector2.down, 3f, groundLayer).collider;
        if (below != null && below.usedByEffector) perch = below;
        body.linearVelocity = direction * speed;
    }

    private void FixedUpdate()
    {
        age += Time.fixedDeltaTime;

        if (age > lifetime || TouchesGround())
        {
            Break();
            return;
        }

        if (IsHostile) Threaten();
        else HitEnemy();
    }

    private void Threaten()
    {
        Ember.ExtinguishWithin(body.position, emberSnuffRadius);
        if (!Physics2D.OverlapCircle(body.position, circle.radius, playerLayer)) return;

        // Dash dan kebal menembusnya: gumpalannya terus melaju.
        if (target.TryTakeHit(Velocity.x >= 0f ? 1f : -1f)) Break();
    }

    private void HitEnemy()
    {
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(body.position, circle.radius, enemyLayer))
        {
            if (!hit.TryGetComponent(out Enemy enemy)) continue;

            // Dihitung sekuat Heavy Strike, jadi juga memecahkan kerak Crusted Ashling.
            enemy.TakeHit(returnDamage, Velocity.x >= 0f ? 1f : -1f, 0.4f, false, HitKind.Heavy);
            EffectPlayer.Play("hit", body.position);
            Break();
            return;
        }
    }

    public bool TakeHit(int damage, float direction, float knockbackDistance, bool isBurst, HitKind kind = HitKind.Strike)
    {
        if (!IsHostile) return true;

        IsHostile = false;
        age = 0f;
        GetComponent<SpriteRenderer>().color = returnedColor;
        body.linearVelocity = ((Vector2)owner.transform.position - body.position).normalized * returnSpeed;
        Returned?.Invoke();
        return true;
    }

    private bool TouchesGround()
    {
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(body.position, circle.radius, groundLayer))
        {
            if (hit == perch) continue;
            if (hit.usedByEffector && Velocity.y >= 0f) continue; // Pijakan satu arah ditembus dari bawah.
            return true;
        }

        return false;
    }

    public void Break()
    {
        if (!gameObject.activeSelf) return;

        EffectPlayer.Play(IsHostile ? "ash_burst" : "ember_land", body.position); // yang dipantulkan sudah membara
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
