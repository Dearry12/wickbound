using UnityEngine;

// Setelah kalah, The Snuffer berdiri di depan tungku sekali lagi tanpa menyerang, lalu minggir.
// Tungkunya baru terbuka setelah itu.
[RequireComponent(typeof(SpriteRenderer))]
public class SnufferFarewell : MonoBehaviour
{
    private enum Step { Hidden, ToFurnace, Block, Aside, Done }

    [SerializeField] private Transform player;
    [SerializeField] private float guardX = 253.2f;
    [SerializeField] private float asideX = 250f;
    [SerializeField] private float walkSpeed = 4f;
    [SerializeField] private float noticeRange = 5f;
    [SerializeField] private float blockTime = 1.5f; // sejak Kindler mendekat

    private SpriteRenderer sprite;
    private GameObject[] seals;
    private Step step;
    private float timer;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        sprite.enabled = false;
    }

    // seals: yang menutup tungku, dibuka setelah ia minggir.
    public void Begin(Vector2 position, GameObject[] newSeals)
    {
        seals = newSeals;
        transform.position = position;
        sprite.enabled = true;
        step = Step.ToFurnace;
    }

    private void Update()
    {
        switch (step)
        {
            case Step.ToFurnace:
                if (WalkTo(guardX)) step = Step.Block;
                break;

            case Step.Block:
                if (Mathf.Abs(player.position.x - transform.position.x) <= noticeRange) timer += Time.deltaTime;
                if (timer >= blockTime) step = Step.Aside;
                break;

            case Step.Aside:
                if (!WalkTo(asideX)) break;
                foreach (GameObject seal in seals) seal.SetActive(false);
                step = Step.Done;
                break;
        }
    }

    // Benar kalau sudah sampai.
    private bool WalkTo(float x)
    {
        Vector3 position = transform.position;
        position.x = Mathf.MoveTowards(position.x, x, walkSpeed * Time.deltaTime);
        transform.position = position;
        return Mathf.Approximately(position.x, x);
    }
}
