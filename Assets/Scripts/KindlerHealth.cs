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

    // Diumumkan saat Kindler beristirahat atau terbentuk lagi. Musuh mendengarkannya.
    public event Action WorldReset;

    private KindlerMovement movement;
    private KindlerWick wick;
    private SpriteRenderer[] sprites;
    private Vector2 checkpoint;
    private int seals;
    private float invulnerableTimer;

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

        // Berkedip selama kebal.
        bool dim = invulnerableTimer > 0f && Mathf.Repeat(Time.time, 0.16f) < 0.08f;
        foreach (SpriteRenderer part in sprites)
        {
            Color color = part.color;
            color.a = dim ? 0.3f : 1f;
            part.color = color;
        }

        if (transform.position.y < fallLimit) Respawn();
    }

    // direction: 1 kalau terdorong ke kanan, -1 ke kiri.
    public bool TryTakeHit(float direction)
    {
        // Dash menembus serangan. Inilah yang membuat "tembus" berani dilakukan.
        if (movement.IsDashing || invulnerableTimer > 0f) return false;

        seals--;
        invulnerableTimer = invulnerableTime;

        if (seals <= 0)
        {
            Respawn();
            return true;
        }

        movement.Knockback(new Vector2(direction * knockbackVelocity.x, knockbackVelocity.y), knockbackDuration);
        return true;
    }

    // Dipanggil Rest Brazier: pulih penuh dan mengingat tempat ini.
    public void Rest(Vector2 position)
    {
        checkpoint = position;
        Restore();
    }

    private void Respawn()
    {
        invulnerableTimer = invulnerableTime;
        movement.Teleport(checkpoint);
        Restore();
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