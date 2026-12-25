using UnityEngine;

// Pijakan rapuh: runtuh sesaat setelah diinjak, lalu terbentuk lagi supaya pemain tidak pernah terjebak.
[RequireComponent(typeof(Collider2D))]
public class CrumblingLedge : MonoBehaviour
{
    [SerializeField] private Transform visual;
    [SerializeField] private float crumbleTime = 0.6f;
    [SerializeField] private float returnTime = 2.5f;
    [SerializeField] private float shake = 0.04f;

    [Header("Serpihan")]
    [SerializeField] private ParticleSystem debris;
    [SerializeField] private int debrisCount = 8;

    [Header("Suara")]
    [SerializeField] private Sound crackSound;    // mulai retak: tanda untuk segera pergi
    [SerializeField] private Sound collapseSound;

    private Collider2D platform;
    private Vector3 restPosition;
    private float timer;
    private bool isStepped;
    private bool isGone;

    private void Awake()
    {
        platform = GetComponent<Collider2D>();
        restPosition = visual.localPosition;
    }

    private void OnCollisionEnter2D(Collision2D collision) => CheckStep(collision);
    private void OnCollisionStay2D(Collision2D collision) => CheckStep(collision);

    // Hanya Kindler yang berdiri di atasnya. Menembus dari bawah tidak dihitung.
    private void CheckStep(Collision2D collision)
    {
        if (isStepped || isGone) return;
        if (!collision.collider.TryGetComponent(out KindlerMovement player)) return;
        if (collision.collider.bounds.min.y < platform.bounds.max.y - 0.1f || player.Velocity.y > 0.01f) return;

        isStepped = true;
        timer = crumbleTime;
        AudioManager.Play(crackSound);
    }

    private void Update()
    {
        if (!isStepped && !isGone) return;

        timer -= Time.deltaTime;

        if (isStepped)
        {
            float side = Mathf.Repeat(timer, 0.1f) < 0.05f ? shake : -shake;
            visual.localPosition = restPosition + Vector3.right * side;
            if (timer <= 0f) Collapse();
            return;
        }

        if (timer <= 0f) SetGone(false);
    }

    private void Collapse()
    {
        isStepped = false;
        timer = returnTime;
        SetGone(true);
        visual.localPosition = restPosition;
        debris.transform.position = platform.transform.position;
        debris.Emit(debrisCount);
        AudioManager.Play(collapseSound);
    }

    private void SetGone(bool gone)
    {
        isGone = gone;
        platform.enabled = !gone;
        visual.gameObject.SetActive(!gone);
    }
}
