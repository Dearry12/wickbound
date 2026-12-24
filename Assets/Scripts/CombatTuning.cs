using UnityEngine;

// Semua angka serangan Kindler di satu aset, supaya mudah dicoba dan dikembalikan.
[CreateAssetMenu(menuName = "Wickbound/Combat Tuning")]
public class CombatTuning : ScriptableObject
{
    // Kerusakan, jangkauan, dan jeda setiap senjata ada di WeaponData.
    [Header("Strike")]
    public float strikeKnockback = 0.4f;
    public float thirdStrikeKnockback = 2f;
    public float thirdStrikeReach = 0.4f; // tambahan jangkauan ke depan, supaya sama dengan gambarnya

    [Header("Heavy Strike: tahan, lalu lepas")]
    public float heavyChargeTime = 0.5f;
    public float heavyKnockback = 3f;
    public float heavyReach = 0.8f;

    [Header("Ignition Burst")]
    public float igniteRadius = 1.5f;
    public int burstDamage = 4;
    public float burstKnockback = 3f;
    public int splashDamage = 2;
    public float splashRadius = 2.5f;
    public bool airBurstRestoresDash = true;

    [Header("Bara kecil dari Twin Sparks")]
    public int smallBurstDamage = 2;
    public float smallBurstWick = 20f;

    [Header("Burst lurus dari Long Match")]
    public float lineHeight = 1.6f;

    [Header("Lapisan lilin dari Wax Ladle")]
    public float coatRadius = 1.5f; // bara sedekat ini menempel

    [Header("Chain Burst: bara lain ikut meledak")]
    public float chainRadius = 3f;
    public float chainDelay = 0.1f;
    public int chainDamage = 2;
    public float chainWick = 10f;

    [Header("Flash Dash: Dash tepat sebelum terkena serangan")]
    public float flashWindow = 0.12f;
    public float flashSlowScale = 0.35f;
    public float flashSlowTime = 0.25f; // detik waktu nyata
    public int hotBurstDamage = 6;
    public float hotEmberLifetime = 3f;

    [Header("Plunge Strike: bawah + Strike di udara")]
    public float plungeSpeed = 20f;
    public float plungeControl = 0.5f; // bagian dari kecepatan lari
    public int plungeDamage = 2;
    public Vector2 plungeHitbox = new Vector2(1.2f, 0.5f);
    public float plungeBounce = 2.2f;
    public float plungeCooldown = 0.4f; // dihitung dari pantulan terakhir

    [Header("Ember Hop: Plunge Strike ke bara")]
    public float emberHopReach = 0.9f;
    public float emberHopHeight = 4f;

    [Header("Ember Throw: melempar bara")]
    public float throwCost = 20f;
    public float throwCooldown = 1f; // lebih pendek dari ini, The Snuffer kalah terlalu cepat
    public float throwDistance = 5f;
    public float throwSpeed = 12f;
    public float throwLift = 6.1f;
    public float throwGravity = 37f;

    [Header("Wildfire: membakar seluruh Wick")]
    public float wildfireMinWick = 70f;
    public int wildfireDamage = 2;
    public float wildfireKnockback = 3f;
    public float wildfireReach = 6f;   // ke setiap sisi
    public float wildfireHeight = 2.2f; // lebih rendah dari satu anak tangga
}
