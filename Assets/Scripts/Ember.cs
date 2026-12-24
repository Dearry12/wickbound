using System.Collections.Generic;
using UnityEngine;

// Satu gumpalan Ember Trail: muncul di titik awal Dash, mengecil, lalu padam.
public class Ember : MonoBehaviour
{
    private const int MaxActive = 3;

    // Daftar semua bara yang sedang menyala, dari yang tertua.
    private static readonly List<Ember> active = new List<Ember>();

    [SerializeField] private float lifetime = 2f;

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