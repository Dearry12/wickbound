using UnityEngine;

// Cahaya di latar yang menyala setelah Kindler lewat: jendela rumah, atau asap lilin di relung.
[RequireComponent(typeof(SpriteRenderer))]
public class PassedLight : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private float distance = 2f; // sejauh ini setelah dilewati
    [SerializeField] private float halfHeight = 9f;
    [SerializeField] private float fadeTime = 0.8f;
    [SerializeField] private float goesOutAfter;  // 0: menyala terus
    [SerializeField] private float strength = 1f;
    [SerializeField] private Sprite[] frames;     // boleh kosong
    [SerializeField] private float frameTime = 0.18f;

    private SpriteRenderer sprite;
    private Color color;
    private float alpha;
    private float litTime;
    private bool isLit;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        color = sprite.color;
        sprite.enabled = false;
    }

    private void Update()
    {
        Vector2 offset = player.position - transform.position;
        bool isPassed = offset.x > distance && offset.x < distance + 6f && Mathf.Abs(offset.y) < halfHeight;
        if (isPassed) isLit = true;
        if (!isLit) return;

        litTime += Time.deltaTime;
        bool isOut = goesOutAfter > 0f && litTime > goesOutAfter;
        alpha = Mathf.MoveTowards(alpha, isOut ? 0f : 1f, Time.deltaTime / fadeTime);
        sprite.enabled = alpha > 0f;
        sprite.color = new Color(color.r, color.g, color.b, color.a * alpha * strength);
        if (frames.Length > 0) sprite.sprite = frames[(int)(Time.time / frameTime) % frames.Length];

        if (isOut && alpha <= 0f)
        {
            isLit = false;
            litTime = 0f;
        }
    }
}
