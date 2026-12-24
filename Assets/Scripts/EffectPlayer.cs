using System;
using System.Collections.Generic;
using UnityEngine;

// Satu efek: deretan frame dan cara memutarnya.
[Serializable]
public class EffectSheet
{
    public string name;
    public Sprite[] frames;
    public float fps = 30f;

    // Setelah frame terakhir, ulangi dari frame ini. -1 berarti selesai.
    public int loopFrom = -1;

    // -1 di belakang musuh dan Kindler, 8 di depan musuh tetapi di belakang Kindler.
    public int sortingOrder = -1;

    // Tetap berjalan normal saat dunia melambat.
    public bool useRealTime;
}

// Satu tempat untuk memutar gambar efek. Script lain cukup memanggil EffectPlayer.Play("burst", posisi).
public class EffectPlayer : MonoBehaviour
{
    private static EffectPlayer instance;

    [SerializeField] private Material material;
    [SerializeField] private EffectSheet[] sheets;

    private readonly Dictionary<string, EffectSheet> byName = new Dictionary<string, EffectSheet>();

    // Efek yang sudah selesai dipakai lagi, jadi tidak ada objek baru di setiap pukulan.
    private readonly List<EffectSprite> pool = new List<EffectSprite>();

    private void Awake()
    {
        instance = this;
        foreach (EffectSheet sheet in sheets) byName[sheet.name] = sheet;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    // follow: efek ikut bergerak bersama objek ini. startTime: mulai dari detik ke berapa.
    // Aman dipanggil walaupun scene tidak punya EffectPlayer, hasilnya null.
    public static EffectSprite Play(string name, Vector2 position, float facing = 1f, Transform follow = null,
        float angle = 0f, float startTime = 0f)
    {
        if (instance == null) return null;

        if (!instance.byName.TryGetValue(name, out EffectSheet sheet))
        {
            Debug.LogWarning($"Efek {name} belum terdaftar di EffectPlayer.");
            return null;
        }

        EffectSprite effect = instance.Take();
        effect.Begin(sheet, position, facing, follow, angle, startTime);
        return effect;
    }

    private EffectSprite Take()
    {
        foreach (EffectSprite effect in pool)
        {
            if (!effect.IsPlaying) return effect;
        }

        var created = new GameObject("Efek").AddComponent<EffectSprite>();
        created.transform.SetParent(transform);
        created.SetMaterial(material);
        pool.Add(created);
        return created;
    }
}
