using UnityEngine;

// Dipasang di objek Effects. Mendengarkan Kindler, lalu melepas partikel di tempat kejadian.
// Tampilan saja. Bentuk, warna, dan batas jumlahnya diatur di tiap Particle System.
public class KindlerEffects : MonoBehaviour
{
    [SerializeField] private KindlerMovement player;

    [Header("Strike dan Burst")]
    [SerializeField] private ParticleSystem hitSparks;
    [SerializeField] private ParticleSystem burstSparks;
    [SerializeField] private ParticleSystem burstRing;
    [SerializeField] private ParticleSystem burstAsh;

    [Header("Gerak dan Wick")]
    [SerializeField] private ParticleSystem landingDust;
    [SerializeField] private ParticleSystem dashDust;
    [SerializeField] private ParticleSystem headSmoke;

    [Header("Jumlah partikel sekali lepas")]
    [SerializeField] private int hitSparkCount = 6;
    [SerializeField] private int burstSparkCount = 16;
    [SerializeField] private int burstAshCount = 8;
    [SerializeField] private int landingDustCount = 6;
    [SerializeField] private int dashDustCount = 4;
    [SerializeField] private int smokeCount = 3;
    [SerializeField] private int chargeSparkCount = 5;

    private KindlerStrike strike;
    private Ignition ignition;
    private KindlerPlunge plunge;
    private KindlerWickVisual wickVisual;
    private Collider2D playerBody;

    private Vector2 Feet => new Vector2(playerBody.bounds.center.x, playerBody.bounds.min.y);

    private void Awake()
    {
        strike = player.GetComponent<KindlerStrike>();
        ignition = player.GetComponent<Ignition>();
        plunge = player.GetComponent<KindlerPlunge>();
        wickVisual = player.GetComponentInChildren<KindlerWickVisual>();
        playerBody = player.GetComponent<Collider2D>();
    }

    private void OnEnable()
    {
        strike.Hit += OnHit;
        strike.Charged += OnCharged;
        ignition.ChainExploded += OnExploded;
        plunge.Bounced += OnBounced;
        plunge.EmberHopped += OnExploded;
        player.FlashDashed += OnFlashDashed;
        player.Landed += OnLanded;
        player.Dashed += OnDashed;
        wickVisual.HeadChanged += OnHeadChanged;
    }

    private void OnDisable()
    {
        strike.Hit -= OnHit;
        strike.Charged -= OnCharged;
        ignition.ChainExploded -= OnExploded;
        plunge.Bounced -= OnBounced;
        plunge.EmberHopped -= OnExploded;
        player.FlashDashed -= OnFlashDashed;
        player.Landed -= OnLanded;
        player.Dashed -= OnDashed;
        wickVisual.HeadChanged -= OnHeadChanged;
    }

    private void OnHit(Vector2 position, bool isBurst)
    {
        if (!isBurst)
        {
            Release(hitSparks, position, hitSparkCount, player.Facing);
            return;
        }

        OnExploded(position);
        Release(burstAsh, position, burstAshCount);
    }

    private void OnExploded(Vector2 position)
    {
        Release(burstRing, position, 1);
        Release(burstSparks, position, burstSparkCount, player.Facing);
    }

    private void OnBounced(Vector2 position)
    {
        Release(hitSparks, position, hitSparkCount, player.Facing);
        Release(landingDust, position, landingDustCount);
    }

    private void OnCharged()
    {
        Release(hitSparks, playerBody.bounds.center, chargeSparkCount, player.Facing);
    }

    private void OnFlashDashed()
    {
        Release(burstRing, playerBody.bounds.center, 1);
    }

    private void OnLanded()
    {
        Release(landingDust, Feet, landingDustCount);
    }

    // Debu terlempar ke belakang, berlawanan dengan arah Dash.
    private void OnDashed()
    {
        Release(dashDust, Feet, dashDustCount, -player.Facing);
    }

    private void OnHeadChanged(Vector2 wickTip)
    {
        Release(headSmoke, wickTip, smokeCount);
    }

    // side: 1 menyembur ke kanan, -1 ke kiri.
    private static void Release(ParticleSystem effect, Vector2 position, int count, float side = 1f)
    {
        effect.transform.position = position;
        effect.transform.localScale = new Vector3(side, 1f, 1f);
        effect.Emit(count);
    }
}
