using UnityEngine;

// The Long Dark: kegelapan yang naik dari bawah selama Kindler mendaki.
// Setiap pelita yang dinyalakan mendorongnya turun dan menahannya sebentar.
public class RisingDark : MonoBehaviour
{
    [SerializeField] private KindlerHealth player;
    [SerializeField] private EmberLamp[] lamps;
    [SerializeField] private LessonLog log;

    [Header("Mulai dan berakhir saat Kindler melewati titik ini")]
    [SerializeField] private float startX;
    [SerializeField] private float endX;

    [Header("Gerak")]
    [SerializeField] private float restY;        // tempat diamnya, di bawah ruangan
    [SerializeField] private float startGap = 8f; // sejauh ini di bawah Kindler saat mulai
    [SerializeField] private float speed = 1f;
    [SerializeField] private float farSpeed = 4f; // mengejar kalau tertinggal jauh
    [SerializeField] private float farGap = 9f;
    [SerializeField] private float holdTime = 5f;
    [SerializeField] private float pushBack = 2.5f;
    [SerializeField] private float sinkSpeed = 12f;

    private const float Reach = 0.4f; // sedalam ini baru dihitung tertelan

    private SpriteRenderer[] sprites;
    private float level;
    private float holdTimer;
    private bool isRising;

    public bool IsRising => isRising;
    public float Level => level;

    // 0 belum mulai, 1 di ujung. Dibaca lapisan latar.
    public float Progress => Mathf.InverseLerp(startX, endX, player.transform.position.x);

    private void Awake()
    {
        sprites = GetComponentsInChildren<SpriteRenderer>();
        level = restY;
        foreach (EmberLamp lamp in lamps) lamp.Lit += OnLit;
        player.WorldReset += Calm;
    }

    private void OnDestroy()
    {
        foreach (EmberLamp lamp in lamps) lamp.Lit -= OnLit;
        player.WorldReset -= Calm;
    }

    private void Update()
    {
        Vector2 position = player.transform.position;
        bool isInside = position.x > startX && position.x < endX && position.y > restY;
        if (isInside && !isRising) Begin(position.y);
        if (!isInside) isRising = false;

        if (isRising) Rise(position.y);
        else level = Mathf.MoveTowards(level, restY, sinkSpeed * Time.deltaTime);

        transform.position = new Vector3(transform.position.x, level, 0f);

        // Selama diam ia tidak terlihat dari ruangan lain.
        foreach (SpriteRenderer sprite in sprites) sprite.enabled = isRising || level > restY;
    }

    private void Begin(float height)
    {
        isRising = true;
        level = Mathf.Max(restY, height - startGap);
    }

    private void Rise(float height)
    {
        holdTimer -= Time.deltaTime;
        if (holdTimer <= 0f) level += (height - level > farGap ? farSpeed : speed) * Time.deltaTime;

        if (player.IsDying || height - 0.7f > level - Reach) return;

        // Tertelan: kembali ke tempat aman terakhir, dan gelapnya mundur dulu.
        Vector2 safe = Refuge.Exists ? Refuge.Position : (Vector2)player.transform.position + Vector2.up * 3f;
        player.ReturnTo(safe);
        level = safe.y - startGap;
        holdTimer = 1.5f;
    }

    private void OnLit(bool byBurst)
    {
        if (!isRising) return;

        holdTimer = holdTime;
        level -= pushBack;
        log.Finish(Lesson.HoldDark);
    }

    private void Calm()
    {
        isRising = false;
        level = restY;
        foreach (EmberLamp lamp in lamps) lamp.Restore();
    }
}
