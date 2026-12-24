using System;
using UnityEngine;

// Wax Seals: nyawa Kindler.
[RequireComponent(typeof(KindlerMovement), typeof(SpriteRenderer))]
public class KindlerHealth : MonoBehaviour
{
    [SerializeField] private int maxSeals = 5;
    [SerializeField] private float invulnerableTime = 1f;
    [SerializeField] private Vector2 knockbackVelocity = new Vector2(8f, 7f);
    [SerializeField] private float knockbackDuration = 0.18f;
    [SerializeField] private float fallLimit = -15f;
    [SerializeField] private float deathDuration = 0.5f;

    // Diumumkan saat Kindler beristirahat atau terbentuk lagi. Musuh mendengarkannya.
    public event Action WorldReset;

    // Didengarkan oleh animasi.
    public event Action Hurt;
    public event Action Died;
    public event Action Respawned;

    // Benar sejak Wax Seal terakhir pecah sampai Kindler terbentuk lagi.
    public bool IsDying { get; private set; }

    private KindlerMovement movement;
    private KindlerWick wick;
    private SpriteRenderer[] sprites;
    private Vector2 checkpoint;
    private int seals;
    private float invulnerableTimer;
    private float deathTimer;

    private void Awake()
    {
        movement = GetComponent<KindlerMovement>();
        wick = GetComponent<KindlerWick>();
        // Semua bagian Kindler: kotak lama, badan, kepala, mata, dan seterusnya.
        sprites = GetComponentsInChildren<SpriteRenderer>(true);
        checkpoint = transform.position;
        seals = maxSeals;
    }

    private void Update()
    {
        invulnerableTimer -= Time.deltaTime;

        // Berkedip selama kebal, tapi tidak saat padam.
        bool dim = !IsDying && invulnerableTimer > 0f && Mathf.Repeat(Time.time, 0.16f) < 0.08f;
        foreach (SpriteRenderer part in sprites)
        {
            Color color = part.color;
            color.a = dim ? 0.3f : 1f;
            part.color = color;
        }

        deathTimer -= Time.deltaTime;
        bool deathFinished = IsDying && deathTimer <= 0f;
        if (deathFinished || transform.position.y < fallLimit) Respawn();
    }

    // direction: 1 kalau terdorong ke kanan, -1 ke kiri.
    public bool TryTakeHit(float direction)
    {
        // Dash menembus serangan. Inilah yang membuat "tembus" berani dilakukan.
        if (IsDying || movement.IsDashing || invulnerableTimer > 0f) return false;

        seals--;
        invulnerableTimer = invulnerableTime;

        if (seals <= 0)
        {
            Die();
            return true;
        }

        movement.Knockback(new Vector2(direction * knockbackVelocity.x, knockbackVelocity.y), knockbackDuration);
        Hurt?.Invoke();
        return true;
    }

    // Dipanggil Rest Brazier: pulih penuh dan mengingat tempat ini.
    public void Rest(Vector2 position)
    {
        if (IsDying) return;

        checkpoint = position;
        Restore();
    }

    // Wax Seals habis: api padam dulu, baru Kindler terbentuk lagi di checkpoint.
    private void Die()
    {
        IsDying = true;
        deathTimer = deathDuration;

        // Dorongan nol = pemain tidak bisa mengendalikan Kindler. Dilebihkan sedikit
        // supaya kendali tidak kembali sebelum Respawn, yang menghapusnya lewat Teleport.
        movement.Knockback(Vector2.zero, deathDuration + 0.1f);
        Died?.Invoke();
    }

    private void Respawn()
    {
        IsDying = false;
        invulnerableTimer = invulnerableTime;
        movement.Teleport(checkpoint);
        Restore();
        Respawned?.Invoke();
    }

    private void Restore()
    {
        seals = maxSeals;
        wick.Model.Refill();
        WorldReset?.Invoke();
    }

    // Tampilan sementara untuk prototipe.
    private void OnGUI()
    {
        var style = new GUIStyle(GUI.skin.label) { fontSize = Screen.height / 25 };
        GUI.Label(new Rect(Screen.width * 0.12f, 20f, Screen.width, Screen.height / 10f), $"Wax Seals: {seals}", style);
    }
}