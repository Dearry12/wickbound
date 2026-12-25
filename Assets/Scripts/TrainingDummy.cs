using System;
using UnityEngine;

// Sasaran latihan yang diam, untuk menguji Strike dan Burst.
[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
public class TrainingDummy : MonoBehaviour, IStrikeTarget
{
    [SerializeField] private int maxHealth = 6;
    [SerializeField] private float knockbackDuration = 0.15f;
    [SerializeField] private float flashDuration = 0.12f;
    [SerializeField] private Color strikeFlash = Color.white;
    [SerializeField] private Color burstFlash = new Color(0.96f, 0.60f, 0.14f);

    [SerializeField] private bool isRooted; // tidak terdorong, supaya tetap di samping baranya

    // Kena pukul. True kalau oleh Burst. Didengarkan oleh BurstPractice.
    public event Action<bool> Struck;

    private Rigidbody2D body;
    private SpriteRenderer sprite;
    private Color normalColor;
    private Vector2 startPosition;
    private int health;
    private float knockbackTimer;
    private float knockbackSpeed;
    private float flashTimer;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        normalColor = sprite.color;
        startPosition = body.position;
        health = maxHealth;
    }

    public void PlaceAt(Vector2 position)
    {
        startPosition = position;
        transform.position = position;
        body.position = position;
    }

    private void Update()
    {
        if (flashTimer <= 0f) return;

        flashTimer -= Time.deltaTime;
        if (flashTimer <= 0f) sprite.color = normalColor;
    }

    private void FixedUpdate()
    {
        float speed = 0f;

        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.fixedDeltaTime;
            speed = knockbackSpeed;
        }

        body.linearVelocity = new Vector2(speed, body.linearVelocity.y);
    }

    public bool TakeHit(int damage, float direction, float knockbackDistance, bool isBurst, HitKind kind = HitKind.Strike)
    {
        health -= damage;
        Debug.Log($"{(isBurst ? "IGNITION BURST" : "Strike")}: -{damage}, sisa {Mathf.Max(health, 0)}");

        sprite.color = isBurst ? burstFlash : strikeFlash;
        flashTimer = flashDuration;
        Struck?.Invoke(isBurst);

        if (health <= 0)
        {
            // Kembali ke posisi awal supaya latihan bisa diulang.
            health = maxHealth;
            knockbackTimer = 0f;
            body.position = startPosition;
            return true;
        }

        if (isRooted) return true;

        knockbackSpeed = direction * knockbackDistance / knockbackDuration;
        knockbackTimer = knockbackDuration;
        return true;
    }
}