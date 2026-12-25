using System.Collections.Generic;
using UnityEngine;

// Satu gumpalan Ember Trail: muncul di titik awal Dash, mengecil, lalu padam.
public class Ember : MonoBehaviour
{
    private const int MaxActive = 3;
    private const float PulseSpeed = 16f;

    // Daftar semua bara yang sedang menyala, dari yang tertua.
    private static readonly List<Ember> active = new List<Ember>();

    public static IReadOnlyList<Ember> Active => active;

    // Dipakai latihan Burst: bara tidak menua, jadi pemain tidak diburu waktu.
    public static bool KeepsBurning { get; set; }

    [SerializeField] private float lifetime = 2f;

    [Header("Gambar api, dari besar ke kecil")]
    [SerializeField] private SpriteRenderer flame;
    [SerializeField] private Sprite[] large;
    [SerializeField] private Sprite[] medium;
    [SerializeField] private Sprite[] small;
    [SerializeField] private Sprite[] hot;
    [SerializeField] private float frameTime = 0.09f;
    [SerializeField] private float groundReach = 1.5f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private CombatTuning tuning;

    // Bara putih panas dari Flash Dash: meledak lebih kuat dan bertahan lebih lama.
    public bool IsHot { get; private set; }

    // Bara kecil dari Twin Sparks: ledakannya lebih lemah.
    public bool IsSmall { get; private set; }

    // Bisa diledakkan atau dipukul sekarang. Diisi BurstMarks, terlihat sebagai denyut.
    public bool IsReady { get; set; }

    // Api di senjata yang ditinggalkan menempel di sana, jadi tidak bisa dipukul.
    public bool CanBeShot => !isPlanted && !IsFlying && carrier == null;

    // Sedang melesat karena dipukul, lihat EmberShot. Selama itu umurnya tidak berjalan.
    public bool IsFlying { get; set; }

    private float age;
    private float pictureTime; // tetap berjalan walaupun umurnya ditahan
    private bool isPlanted; // Left Flame: apinya di ujung senjata yang tertancap

    // Musuh tempat bara ini menempel, atau null.
    private Enemy carrier;
    private Vector3 carrierOffset;

    // Sisa umur bara yang paling baru: 1 baru muncul, 0 tidak ada bara. Didengarkan oleh suara.
    public static float Glow
    {
        get
        {
            float glow = 0f;
            foreach (Ember ember in active) glow = Mathf.Max(glow, 1f - ember.age / ember.lifetime);
            return glow;
        }
    }

    // Bara lahir setinggi badan Kindler. Apinya digambar di lantai kalau lantainya dekat.
    private void Start()
    {
        if (carrier == null && !isPlanted) DropFlame();
        ShowFlame();
    }

    // Left Flame. Apinya tetap di titik ini, tidak dijatuhkan ke lantai dan tidak ditarik lilin.
    public void Plant(float newLifetime, Vector2 flamePoint)
    {
        lifetime = newLifetime;
        isPlanted = true;
        flame.transform.position = flamePoint;
    }

    // Percikan yang melompat: apinya ikut di titik baranya sendiri.
    public void Carry(Vector2 position)
    {
        transform.position = position;
        flame.transform.localPosition = Vector3.zero;
    }

    // Gambar api kecil pada detik ini, untuk garis api Long Match.
    public Sprite SmallFlame(float time) => small[(int)(time / frameTime) % small.Length];

    public void DropFlame()
    {
        RaycastHit2D ground = Physics2D.Raycast(transform.position, Vector2.down, groundReach, groundLayer);
        if (ground) flame.transform.position = ground.point;
    }

    // Dari Ember Throw: ikut bergerak bersama musuhnya sampai musuh itu kalah.
    public void StickTo(Enemy enemy)
    {
        carrier = enemy;
        carrierOffset = transform.position - enemy.transform.position;
    }

    // Musuh yang terlapisi lilin menarik bara di dekatnya.
    private void StickToWax()
    {
        Enemy enemy = Enemy.FindCoated(transform.position, tuning.coatRadius);
        if (enemy == null) return;

        StickTo(enemy);
        flame.transform.localPosition = Vector3.zero; // apinya di badan musuh, bukan di lantai
    }

    private void FollowCarrier()
    {
        if (!carrier.IsDefeated)
        {
            transform.position = carrier.transform.position + carrierOffset;
            return;
        }

        carrier = null;
        DropFlame();
    }

    private void OnEnable()
    {
        active.Add(this);
        if (active.Count > MaxActive) active[0].Extinguish();
    }

    private void OnDisable()
    {
        active.Remove(this);
    }

    private void Update()
    {
        if (!KeepsBurning && !IsFlying) age += Time.deltaTime;
        pictureTime += Time.deltaTime;

        if (age >= lifetime)
        {
            Extinguish();
            return;
        }

        if (carrier != null) FollowCarrier();
        else if (!isPlanted && !IsFlying) StickToWax();
        ShowFlame();
    }

    // Ukuran api memberi tahu pemain sisa umur bara tanpa UI.
    private void ShowFlame()
    {
        float left = 1f - age / lifetime;
        Sprite[] frames = left > 0.6f && !IsSmall ? large : left > 0.3f ? medium : small;
        if (IsHot && left > 0.3f) frames = hot;

        flame.sprite = frames[(int)(pictureTime / frameTime) % frames.Length];
        float pulse = IsReady ? 1.2f + 0.2f * Mathf.Sin(pictureTime * PulseSpeed) : 1f;
        flame.transform.localScale = new Vector3(pulse, pulse, 1f);
    }

    // Bara dari Ember Throw.
    public void BurnFor(float seconds)
    {
        lifetime = seconds;
    }

    public void MakeSmall()
    {
        IsSmall = true;
    }

    public void MakeHot(float hotLifetime)
    {
        IsHot = true;
        lifetime = hotLifetime;
    }

    public void Extinguish()
    {
        gameObject.SetActive(false); // Langsung keluar dari daftar.
        Destroy(gameObject);
    }

    // Memadamkan semua bara dalam radius, misalnya saat tudung The Snuffer menghantam.
    public static void ExtinguishWithin(Vector2 position, float radius)
    {
        // Disalin dulu, karena Extinguish mengubah daftar yang sedang dibaca.
        foreach (Ember ember in active.ToArray())
        {
            if (Vector2.Distance(position, ember.transform.position) <= radius) ember.Extinguish();
        }
    }

    // Menambahkan bara dalam radius ke daftar, tanpa mengulang yang sudah ada.
    public static void CollectWithin(Vector2 position, float radius, List<Ember> result)
    {
        foreach (Ember ember in active)
        {
            bool isClose = Vector2.Distance(position, ember.transform.position) <= radius;
            if (isClose && !result.Contains(ember)) result.Add(ember);
        }
    }

    // Semua bara yang terlihat di layar, dari yang tertua.
    public static List<Ember> CollectVisible(Camera view)
    {
        var result = new List<Ember>();
        foreach (Ember ember in active)
        {
            Vector3 point = view.WorldToViewportPoint(ember.transform.position);
            if (point.x >= 0f && point.x <= 1f && point.y >= 0f && point.y <= 1f) result.Add(ember);
        }

        return result;
    }

    // Bara terdekat dari badan setinggi apa pun. Jarak diukur dari garis tengah badan,
    // jadi bara di lantai tetap dekat dengan kaki musuh yang tinggi seperti The Snuffer.
    public static Ember FindNearest(Bounds body, float radius, out float distance)
    {
        Ember nearest = null;
        distance = radius;

        foreach (Ember ember in active)
        {
            Vector2 position = ember.transform.position;
            var closest = new Vector2(body.center.x, Mathf.Clamp(position.y, body.min.y, body.max.y));
            float gap = Vector2.Distance(position, closest);
            if (gap > distance) continue;

            nearest = ember;
            distance = gap;
        }

        return nearest;
    }

    // Mengembalikan bara terdekat dalam radius, atau null kalau tidak ada.
    public static Ember FindNearest(Vector2 position, float radius)
    {
        Ember nearest = null;
        float nearestDistance = radius;

        foreach (Ember ember in active)
        {
            float distance = Vector2.Distance(position, ember.transform.position);
            if (distance <= nearestDistance)
            {
                nearest = ember;
                nearestDistance = distance;
            }
        }

        return nearest;
    }
}