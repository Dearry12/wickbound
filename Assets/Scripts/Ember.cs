using System.Collections.Generic;
using UnityEngine;

// Satu gumpalan Ember Trail: muncul di titik awal Dash, mengecil, lalu padam.
public class Ember : MonoBehaviour
{
    private const int MaxActive = 3;

    // Daftar semua bara yang sedang menyala, dari yang tertua.
    private static readonly List<Ember> active = new List<Ember>();

    [SerializeField] private float lifetime = 2f;

    // Bara putih panas dari Flash Dash: Wick Core, lebih besar, dan meledak lebih kuat.
    private static readonly Color HotColor = new Color(1f, 0.95f, 0.77f);
    private const float HotScale = 1.4f;

    public bool IsHot { get; private set; }

    private Vector3 startScale;
    private float age;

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

    private void Awake()
    {
        startScale = transform.localScale;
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
        age += Time.deltaTime;

        if (age >= lifetime)
        {
            Extinguish();
            return;
        }

        // Ukuran memberi tahu pemain sisa umur bara tanpa UI.
        transform.localScale = startScale * Mathf.Lerp(1f, 0.3f, age / lifetime);
    }

    public void MakeHot(float hotLifetime)
    {
        IsHot = true;
        lifetime = hotLifetime;
        startScale *= HotScale;
        GetComponent<SpriteRenderer>().color = HotColor;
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