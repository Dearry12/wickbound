using UnityEngine;

// Dipasang di objek Effects. Mendengarkan Kindler, lalu memutar efek di tempat kejadian.
// Tampilan saja: gambar lewat EffectPlayer, debu dan asap lewat Particle System.
public class KindlerEffects : MonoBehaviour
{
    [SerializeField] private KindlerMovement player;

    [Header("Partikel")]
    [SerializeField] private ParticleSystem burstAsh;
    [SerializeField] private ParticleSystem landingDust;
    [SerializeField] private ParticleSystem dashDust;
    [SerializeField] private ParticleSystem headSmoke;

    [Header("Jumlah partikel sekali lepas")]
    [SerializeField] private int burstAshCount = 8;
    [SerializeField] private int landingDustCount = 6;
    [SerializeField] private int dashDustCount = 4;
    [SerializeField] private int smokeCount = 3;

    [Header("Heavy Strike")]
    // Ketukan biasa tidak pernah selama ini, jadi pusaran api tidak muncul di setiap Strike.
    [SerializeField] private float chargeEffectDelay = 0.12f;
    [SerializeField] private float groundReach = 1f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Burst lurus")]
    [SerializeField] private float lineEffectGap = 1.6f;

    [Header("Pukulan yang memantul")]
    [SerializeField] private Color blockedColor = new Color(0.42f, 0.55f, 0.80f);

    private static readonly float[] HitTilt = { -20f, 25f, 0f };

    private KindlerStrike strike;
    private KindlerWeapons weapons;
    private Ignition ignition;
    private KindlerPlunge plunge;
    private KindlerSkills skills;
    private KindlerWickVisual wickVisual;
    private Collider2D playerBody;

    // Dua efek ini terus berputar sampai gerakannya selesai.
    private EffectSprite chargeEffect;
    private EffectSprite plungeEffect;

    private Vector2 Feet => new Vector2(playerBody.bounds.center.x, playerBody.bounds.min.y);

    private void Awake()
    {
        strike = player.GetComponent<KindlerStrike>();
        weapons = player.GetComponent<KindlerWeapons>();
        ignition = player.GetComponent<Ignition>();
        plunge = player.GetComponent<KindlerPlunge>();
        skills = player.GetComponent<KindlerSkills>();
        wickVisual = player.GetComponentInChildren<KindlerWickVisual>();
        playerBody = player.GetComponent<Collider2D>();
    }

    private void OnEnable()
    {
        strike.Hit += OnHit;
        strike.Blocked += OnBlocked;
        strike.Struck += OnStruck;
        ignition.Exploded += OnExploded;
        ignition.LineExploded += OnLineExploded;
        ignition.ChainExploded += OnChainExploded;
        plunge.Bounced += OnBounced;
        plunge.EmberHopped += OnEmberHopped;
        skills.WildfireLit += OnWildfireLit;
        player.FlashDashed += OnFlashDashed;
        player.Landed += OnLanded;
        player.Dashed += OnDashed;
        wickVisual.HeadChanged += OnHeadChanged;
    }

    private void OnDisable()
    {
        strike.Hit -= OnHit;
        strike.Blocked -= OnBlocked;
        strike.Struck -= OnStruck;
        ignition.Exploded -= OnExploded;
        ignition.LineExploded -= OnLineExploded;
        ignition.ChainExploded -= OnChainExploded;
        plunge.Bounced -= OnBounced;
        plunge.EmberHopped -= OnEmberHopped;
        skills.WildfireLit -= OnWildfireLit;
        player.FlashDashed -= OnFlashDashed;
        player.Landed -= OnLanded;
        player.Dashed -= OnDashed;
        wickVisual.HeadChanged -= OnHeadChanged;
    }

    private void Update()
    {
        if (strike.ChargeTime > chargeEffectDelay && chargeEffect == null)
        {
            chargeEffect = EffectPlayer.Play("charge", player.transform.position, player.Facing, player.transform, 0f, strike.ChargeTime);
        }
        else if (strike.ChargeTime <= 0f)
        {
            StopEffect(ref chargeEffect);
        }

        if (player.IsPlunging && plungeEffect == null)
        {
            plungeEffect = EffectPlayer.Play("plunge", player.transform.position, player.Facing, player.transform);
        }
        else if (!player.IsPlunging)
        {
            StopEffect(ref plungeEffect);
        }
    }

    private static void StopEffect(ref EffectSprite effect)
    {
        if (effect != null) effect.Stop();
        effect = null;
    }

    private void OnStruck(bool hitSomething)
    {
        // Setiap senjata punya gambarnya sendiri, sepanjang jangkauan hitbox-nya.
        string swing = strike.IsUpward ? "up" : strike.IsHeavy ? "heavy" : (strike.ComboStep + 1).ToString();
        EffectPlayer.Play(weapons.Current.slash + "_" + swing, player.transform.position, player.Facing, player.transform);
    }

    // Burst punya gambar ledakannya sendiri.
    private void OnHit(Vector2 position, bool isBurst)
    {
        if (isBurst) return;

        // Miringnya mengikuti ayunan: turun, naik, lalu lurus.
        float tilt = strike.IsUpward ? 90f : weapons.Current.hitsStraight ? 0f : HitTilt[strike.ComboStep];
        EffectPlayer.Play(weapons.Current.hitEffect, position, player.Facing, null, tilt * player.Facing);
        if (weapons.Current.coatTime > 0f) EffectPlayer.Play("coat", position, player.Facing);
    }

    // Percikan yang sama, tetapi dingin: pukulannya tidak mempan.
    private void OnBlocked(Vector2 position)
    {
        EffectSprite spark = EffectPlayer.Play("hit", position, player.Facing);
        if (spark != null) spark.Tint(blockedColor);
    }

    private void OnExploded(Vector2 position, bool isHot)
    {
        EffectPlayer.Play(isHot ? "burst_hot" : "burst", position);
        Release(burstAsh, position, burstAshCount);
    }

    // Ledakan kecil berjajar ke depan.
    private void OnLineExploded(Vector2 start, float direction, float length)
    {
        for (float distance = lineEffectGap; distance <= length; distance += lineEffectGap)
        {
            EffectPlayer.Play("burst_chain", start + Vector2.right * (direction * distance));
        }
    }

    private void OnChainExploded(Vector2 position)
    {
        EffectPlayer.Play("burst_chain", position);
    }

    private void OnBounced(Vector2 position)
    {
        EffectPlayer.Play("plunge_hit", position);
    }

    private void OnEmberHopped(Vector2 position)
    {
        RaycastHit2D ground = Physics2D.Raycast(position, Vector2.down, groundReach, groundLayer);
        EffectPlayer.Play("ember_hop", ground ? ground.point : position);
    }

    private void OnWildfireLit(Vector2 floor)
    {
        EffectPlayer.Play("wildfire", floor);
    }

    // Dash ke atas memutar gambar yang sama.
    private void OnFlashDashed()
    {
        bool isUpward = player.DashDirection.y > 0f;
        EffectPlayer.Play("flash_dash", player.transform.position, isUpward ? 1f : player.Facing, null, isUpward ? 90f : 0f);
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
