using System.Collections.Generic;
using UnityEngine;

// Left Flame: senjata lama tertancap di lantai dan masih menyala sebentar.
// Apinya adalah Ember biasa, jadi bisa dipicu Burst dan dipadamkan tudung The Snuffer.
// Setiap senjata menambahkan sifatnya sendiri.
public class LeftFlame : MonoBehaviour
{
    private const float FloorReach = 12f;
    private const float BodyHeight = 0.7f; // sama dengan bara dari Dash, supaya aturan ledaknya sama
    private const float PlantDepth = 0.12f;
    private const float FlameGap = 0.6f;
    private const int WeaponOrder = 1;

    private CombatTuning tuning;
    private LayerMask enemyLayer;
    private WeaponData weapon;
    private float facing;
    private Ember ember;
    private float age;
    private float lifetime;
    private Vector2 floor;
    private float lineLength;

    private readonly List<SpriteRenderer> stuck = new List<SpriteRenderer>();
    private readonly List<SpriteRenderer> lineFlames = new List<SpriteRenderer>();
    private readonly HashSet<IStrikeTarget> burned = new HashSet<IStrikeTarget>();

    // False kalau tidak ada lantai di bawah Kindler.
    public static bool Leave(Ember prefab, WeaponData weapon, Vector2 from, float facing, CombatTuning tuning,
        LayerMask enemies, LayerMask ground)
    {
        RaycastHit2D hit = Physics2D.Raycast(from, Vector2.down, FloorReach, ground);
        if (!hit) return false;

        var left = new GameObject("Left Flame").AddComponent<LeftFlame>();
        left.weapon = weapon;
        left.tuning = tuning;
        left.enemyLayer = enemies;
        left.facing = facing;
        left.floor = hit.point;
        left.lifetime = weapon.kind == WeaponKind.Taper ? tuning.leftTaperLifetime : tuning.leftFlameLifetime;
        left.Begin(prefab, ground);
        return true;
    }

    private void Begin(Ember prefab, LayerMask ground)
    {
        Material material = prefab.GetComponentInChildren<SpriteRenderer>().sharedMaterial;
        Vector2 tip = Stick(weapon.inHand, 0f, material);

        ember = Instantiate(prefab, floor + Vector2.up * BodyHeight, Quaternion.identity);
        ember.Plant(lifetime, tip);

        switch (weapon.kind)
        {
            case WeaponKind.TwinSparks:
                Vector2 secondTip = Stick(weapon.inOffHand, -facing * 0.4f, material);
                Ember second = Instantiate(prefab, floor + new Vector2(-facing * 0.4f, BodyHeight), Quaternion.identity);
                second.Plant(lifetime, secondTip);
                var chosen = new List<Enemy>(); // supaya percikan kedua memilih musuh lain, kalau ada
                MakeSpark(ember, tuning.sparkDelay, chosen);
                MakeSpark(second, tuning.sparkDelay * 1.6f, chosen);
                break;

            case WeaponKind.LongMatch:
                LightLine(material, ground);
                break;

            case WeaponKind.WaxLadle:
                PourWax(material);
                break;
        }
    }

    // Gagangnya masuk ke lantai, ujungnya ke atas. Mengembalikan letak ujungnya.
    private Vector2 Stick(Sprite picture, float offset, Material material)
    {
        SpriteRenderer part = CreatePart(picture, material, WeaponOrder);
        part.transform.position = floor + new Vector2(offset, weapon.buttReach - PlantDepth);
        part.transform.rotation = Quaternion.Euler(0f, 0f, 90f); // digambar mendatar, ujungnya di kanan
        stuck.Add(part);
        return floor + new Vector2(offset, weapon.buttReach + weapon.tipReach - PlantDepth);
    }

    private void MakeSpark(Ember spark, float delay, List<Enemy> chosen)
    {
        spark.MakeSmall();
        spark.gameObject.AddComponent<HoppingSpark>().Begin(spark, delay, tuning, chosen);
    }

    // Api pendek ke depan, berhenti di dinding atau di tepi lantai.
    private void LightLine(Material material, LayerMask ground)
    {
        for (float x = FlameGap; x <= tuning.flameLineLength + 0.01f; x += FlameGap)
        {
            Vector2 point = floor + new Vector2(facing * x, 0.3f);
            bool isWall = Physics2D.OverlapPoint(point, ground) != null;
            if (isWall || !Physics2D.Raycast(point, Vector2.down, 0.5f, ground)) break;

            SpriteRenderer flame = CreatePart(ember.SmallFlame(0f), material, WeaponOrder + 1);
            flame.transform.position = floor + Vector2.right * (facing * x);
            lineFlames.Add(flame);
            lineLength = x;
        }
    }

    private void PourWax(Material material)
    {
        SpriteRenderer pool = CreatePart(tuning.waxPool, material, 0);
        pool.transform.position = floor;
        stuck.Add(pool);
    }

    private SpriteRenderer CreatePart(Sprite picture, Material material, int order)
    {
        var part = new GameObject(picture.name).AddComponent<SpriteRenderer>();
        part.transform.SetParent(transform, false);
        part.sprite = picture;
        part.sharedMaterial = material;
        part.sortingOrder = order;
        return part;
    }

    private void Update()
    {
        age += Time.deltaTime;

        // Padam karena waktu, Burst, atau tudung The Snuffer. Percikan Twin Sparks sudah pergi, jadi belatinya menunggu waktu.
        bool isOut = weapon.kind != WeaponKind.TwinSparks && ember == null;
        if (isOut || age >= lifetime)
        {
            Destroy(gameObject);
            return;
        }

        float fade = Mathf.Clamp01((lifetime - age) / 0.4f);
        foreach (SpriteRenderer part in stuck) part.color = new Color(1f, 1f, 1f, fade);

        for (int i = 0; i < lineFlames.Count; i++) lineFlames[i].sprite = ember.SmallFlame(age + i * 0.05f);
    }

    private void FixedUpdate()
    {
        if (ember == null) return;
        if (weapon.kind == WeaponKind.LongMatch) BurnLine();
        if (weapon.kind == WeaponKind.WaxLadle) SlowInPool();
    }

    private void BurnLine()
    {
        var center = floor + new Vector2(facing * lineLength * 0.5f, 0.4f);
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(center, new Vector2(lineLength, 0.8f), 0f, enemyLayer))
        {
            if (hit.isTrigger || !hit.TryGetComponent(out IStrikeTarget target) || !burned.Add(target)) continue;
            target.TakeHit(tuning.flameLineDamage, facing, tuning.strikeKnockback, false);
        }
    }

    private void SlowInPool()
    {
        var size = new Vector2(tuning.waxPoolWidth, 0.8f);
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(floor + Vector2.up * 0.4f, size, 0f, enemyLayer))
        {
            if (hit.TryGetComponent(out Enemy enemy)) enemy.Slow(tuning.waxPoolSlow, 0.2f);
        }
    }
}
