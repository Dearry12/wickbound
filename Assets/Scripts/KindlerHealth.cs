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

    private KindlerMovement movement;
    private KindlerWick wick;
    private SpriteRenderer sprite;
    private Vector2 startPosition;
    private int seals;
    private float invulnerableTimer;

    private void Awake()
    {
        movement = GetComponent<KindlerMovement>();
        wick = GetComponent<KindlerWick>();
        sprite = GetComponent<SpriteRenderer>();
        startPosition = transform.position;
        seals = maxSeals;
    }

    private void Update()
    {
        invulnerableTimer -= Time.deltaTime;

        // Berkedip selama kebal.
        Color color = sprite.color;
        bool dim = invulnerableTimer > 0f && Mathf.Repeat(Time.time, 0.16f) < 0.08f;
        color.a = dim ? 0.3f : 1f;
        sprite.color = color;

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

    private void Respawn()
    {
        seals = maxSeals;
        invulnerableTimer = invulnerableTime;
        wick.Model.Refill();
        movement.Teleport(startPosition);
    }

    // Tampilan sementara untuk prototipe.
    private void OnGUI()
    {
        var style = new GUIStyle(GUI.skin.label) { fontSize = Screen.height / 25 };
        GUI.Label(new Rect(Screen.width * 0.12f, 20f, Screen.width, Screen.height / 10f), $"Wax Seals: {seals}", style);
    }
}