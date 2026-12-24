using UnityEngine;

// Gumpalan lilin yang menutup jalan. Meleleh selama ada bara di dekatnya, dan tidak pernah membeku lagi,
// jadi satu bara yang lama atau banyak bara yang singkat sama-sama bisa membukanya.
[RequireComponent(typeof(Collider2D), typeof(SpriteRenderer))]
public class WaxBlock : MonoBehaviour
{
    [SerializeField] private float meltTime = 3.5f;
    [SerializeField] private float reach = 2f; // diukur dari pinggir gumpalannya

    private Collider2D block;
    private SpriteRenderer sprite;
    private Vector3 fullScale;
    private Vector3 floor;
    private float melted;

    // 0 utuh, 1 habis. Dibaca oleh uji.
    public float Progress => melted / meltTime;

    private void Awake()
    {
        block = GetComponent<Collider2D>();
        sprite = GetComponent<SpriteRenderer>();
        fullScale = transform.localScale;
        floor = transform.position; // titik tumpu gambarnya di bawah
    }

    private void Update()
    {
        if (!IsHeated()) return;

        melted += Time.deltaTime;
        float left = 1f - Mathf.Clamp01(Progress);
        transform.localScale = new Vector3(fullScale.x * (1f + 0.35f * (1f - left)), fullScale.y * Mathf.Max(left, 0.05f), 1f);
        transform.position = floor;
        sprite.color = Color.Lerp(new Color(1f, 0.8f, 0.55f), Color.white, left);

        // Cukup rendah untuk dilangkahi.
        if (left < 0.3f) block.enabled = false;
        if (left <= 0f) gameObject.SetActive(false);
    }

    private bool IsHeated()
    {
        foreach (Ember ember in Ember.Active)
        {
            Vector2 position = ember.transform.position;
            if (Vector2.Distance(sprite.bounds.ClosestPoint(position), position) <= reach) return true;
        }

        return false;
    }
}
