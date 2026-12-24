using UnityEngine;

// Setelah kalah, The Snuffer berdiri di depan tungku sekali lagi tanpa menyerang, lalu minggir.
// Tungkunya baru terbuka setelah itu.
[RequireComponent(typeof(SpriteRenderer))]
public class SnufferFarewell : MonoBehaviour
{
    private enum Step { Hidden, Rise, ToFurnace, Block, Aside, Done }

    private const float PixelsPerUnit = 32f;

    [SerializeField] private EnemyClips clips;
    [SerializeField] private float bodyHeight = 4f;
    [SerializeField] private float riseTime = 0.9f;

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
    private float poseTime;
    private float x;
    private float floorY;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        sprite.enabled = false;
    }

    // seals: yang menutup tungku, dibuka setelah ia minggir.
    public void Begin(Vector2 position, GameObject[] newSeals)
    {
        seals = newSeals;
        x = position.x;
        floorY = position.y - bodyHeight * 0.5f;
        sprite.color = Color.clear; // tanpa campuran warna
        sprite.enabled = true;
        poseTime = 0f;
        step = Step.Rise;
        Show("rise", 0f);
    }

    private void Update()
    {
        switch (step)
        {
            case Step.Rise:
                poseTime += Time.deltaTime;
                Show("rise", poseTime / riseTime);
                if (poseTime >= riseTime) step = Step.ToFurnace;
                break;

            case Step.ToFurnace:
                if (WalkTo(guardX)) step = Step.Block;
                break;

            case Step.Block:
                Rest();
                if (Mathf.Abs(player.position.x - x) <= noticeRange) timer += Time.deltaTime;
                if (timer >= blockTime) step = Step.Aside;
                break;

            case Step.Aside:
                if (!WalkTo(asideX)) break;
                foreach (GameObject seal in seals) seal.SetActive(false);
                step = Step.Done;
                break;

            case Step.Done:
                Rest();
                break;
        }
    }

    // Benar kalau sudah sampai.
    private bool WalkTo(float goal)
    {
        float before = x;
        x = Mathf.MoveTowards(x, goal, walkSpeed * Time.deltaTime);
        if (x != before) sprite.flipX = x < before;

        // Langkahnya mengikuti jarak, jadi kakinya tidak bergeser.
        poseTime += Mathf.Abs(x - before) / clips.Find("walk").stride;
        Show("walk", poseTime % 1f);
        return Mathf.Approximately(x, goal);
    }

    // Berdiri diam sambil terengah.
    private void Rest()
    {
        poseTime += Time.deltaTime / clips.Find("breather").seconds;
        Show("breather", poseTime % 1f);
    }

    private void Show(string clipName, float progress)
    {
        Sprite[] frames = clips.Find(clipName).frames;
        sprite.sprite = frames[Mathf.Min((int)(progress * frames.Length), frames.Length - 1)];
        transform.position = new Vector2(Mathf.Round(x * PixelsPerUnit), Mathf.Round(floorY * PixelsPerUnit)) / PixelsPerUnit;
    }
}
