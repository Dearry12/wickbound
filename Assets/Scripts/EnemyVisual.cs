using UnityEngine;

// Gambar musuh. Hanya membaca keadaan Enemy: hitbox, waktu, dan serangannya tidak diatur di sini.
// Lama ancang-ancang dan serangan mengikuti kode, jadi gambar tidak pernah lebih lambat dari serangannya.
[RequireComponent(typeof(SpriteRenderer))]
public class EnemyVisual : MonoBehaviour
{
    private const float PixelsPerUnit = 32f;

    [SerializeField] private Enemy enemy;
    [SerializeField] private EnemyClips clips;

    // Yang berjalan ditempel di lantai, yang terbang di tengah badannya.
    [SerializeField] private bool standsOnGround = true;

    // Seberapa kuat warna kedipan menutupi gambarnya. Tidak penuh, supaya bentuknya tetap terbaca.
    [SerializeField, Range(0f, 1f)] private float flashStrength = 0.85f;

    private SpriteRenderer sprite;
    private EnemyClip clip;
    private int frame;
    private float time;
    private float lastX;
    private bool playsDeath;

    // Letak tangan pada gambar yang sedang tampil. Dipakai batang tudung.
    public Vector2 Hand
    {
        get
        {
            if (clip == null || clip.hands.Length == 0) return transform.position;

            Vector2 hand = clip.hands[frame];
            if (sprite.flipX) hand.x = -hand.x;
            return (Vector2)transform.position + hand;
        }
    }

    // Dibaca oleh uji.
    public string ClipName => clip != null ? clip.name : "";
    public int Frame => frame;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        lastX = enemy.transform.position.x;
    }

    private void OnEnable()
    {
        enemy.Defeated += OnDefeated;
    }

    private void OnDisable()
    {
        enemy.Defeated -= OnDefeated;
    }

    // Hanya kalau dikalahkan sekarang. Yang sudah kalah di simpanan tidak runtuh lagi.
    private void OnDefeated()
    {
        playsDeath = true;
        Switch("death");
    }

    // Setelah semua Update dan fisika, supaya gambar tidak tertinggal dari badannya.
    private void LateUpdate()
    {
        if (enemy.IsDefeated)
        {
            bool finished = clip == null || time >= clip.seconds;
            sprite.enabled = playsDeath && !finished && enemy.PlaysDeath;
            Advance(-1f);
            sprite.color = enemy.FlashTint(flashStrength);
            return;
        }

        playsDeath = false;
        sprite.enabled = true;
        Place();
        Switch(enemy.Pose);
        Advance(enemy.PoseProgress);

        sprite.flipX = enemy.Facing < 0f;
        sprite.color = enemy.FlashTint(flashStrength);
    }

    private void Switch(string clipName)
    {
        if (clip != null && clip.name == clipName) return;

        EnemyClip next = clips.Find(clipName);
        if (next == null) return; // Gerakannya belum ada: gambar sebelumnya bertahan.

        clip = next;
        time = 0f;
    }

    // progress 0 sampai 1: gambar mengikuti waktu di kode. Negatif: diputar dengan waktunya sendiri.
    private void Advance(float progress)
    {
        if (clip == null) return;

        int count = clip.frames.Length;
        float moved = Mathf.Abs(enemy.transform.position.x - lastX);
        lastX = enemy.transform.position.x;

        if (progress >= 0f && !clip.loop)
        {
            frame = Mathf.Min((int)(progress * count), count - 1);
        }
        else
        {
            time += clip.stride > 0f ? moved / clip.stride * clip.seconds : Time.deltaTime;
            int step = (int)(time / clip.seconds * count);
            frame = clip.loop ? step % count : Mathf.Min(step, count - 1);
        }

        sprite.sprite = clip.frames[frame];
    }

    // Badan musuh berupa kotak yang diskalakan. Gambarnya tidak boleh ikut melar.
    private void Place()
    {
        Vector3 size = enemy.transform.lossyScale;
        transform.localScale = new Vector3(1f / size.x, 1f / size.y, 1f);

        Vector2 point = enemy.transform.position;
        if (standsOnGround) point.y -= size.y * 0.5f;
        point.x = Mathf.Round(point.x * PixelsPerUnit) / PixelsPerUnit;
        point.y = Mathf.Round(point.y * PixelsPerUnit) / PixelsPerUnit;
        transform.position = point;
    }
}
