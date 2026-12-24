using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Gumpalan jelaga yang menutup jalan. Bisa dipukul, tetapi hanya pecah oleh Ignition Burst.
[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class SootKnot : MonoBehaviour, IStrikeTarget
{
    [Header("Yang terjadi saat pecah")]
    [SerializeField] private GameObject[] removeOnBreak;
    [SerializeField] private Door door;
    [SerializeField] private Light2D beacon;
    [SerializeField] private float beaconRadius = 8f;
    [SerializeField] private float beaconIntensity = 1f;
    [SerializeField] private float lightUpTime = 0.8f;

    // Setelah menyala, warna di sekitarnya perlahan menghangat. Tampilan saja.
    [SerializeField] private float warmUpTime = 3f;
    [SerializeField] private Color firstColor = new Color(0.80f, 0.86f, 1f);
    [SerializeField] private Color warmColor = new Color(1f, 0.62f, 0.32f);

    [Header("Tampilan")]
    [SerializeField] private float flashDuration = 0.12f;
    [SerializeField] private Sprite hitSprite;
    [SerializeField] private ParticleSystem shards;
    [SerializeField] private int shardCount = 14;

    // Didengarkan oleh suara.
    public event Action Broken;
    public event Action Resisted; // Strike biasa tidak mempan

    // Dibaca oleh simpanan.
    public bool IsBroken => isBroken;

    private SpriteRenderer sprite;
    private Collider2D knotCollider;
    private Sprite normalSprite;
    private float flashTimer;
    private float lightTimer;
    private bool isBroken;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        knotCollider = GetComponent<Collider2D>();
        normalSprite = sprite.sprite;
        SetBeacon(0f);
    }

    private void Update()
    {
        if (isBroken)
        {
            if (lightTimer >= Mathf.Max(lightUpTime, warmUpTime)) return;

            lightTimer += Time.deltaTime;
            SetBeacon(Mathf.Clamp(lightTimer / lightUpTime, 0f, 1f));
            if (beacon != null) beacon.color = Color.Lerp(firstColor, warmColor, lightTimer / warmUpTime);
            return;
        }

        flashTimer -= Time.deltaTime;
        sprite.sprite = flashTimer > 0f ? hitSprite : normalSprite;
    }

    // Strike biasa hanya membuatnya membara sesaat: petunjuk bahwa ia butuh api yang lebih besar.
    public bool TakeHit(int damage, float direction, float knockbackDistance, bool isBurst, HitKind kind = HitKind.Strike)
    {
        if (isBroken) return true;

        flashTimer = flashDuration;
        if (!isBurst)
        {
            Resisted?.Invoke();
            return true;
        }

        Break(false);
        EffectPlayer.Play("crust_break", transform.position);
        shards.transform.position = transform.position;
        shards.Emit(shardCount);
        Broken?.Invoke();
        return true;
    }

    // Sudah dipecahkan di permainan sebelumnya: jalan terbuka tanpa suara.
    public void RestoreBroken()
    {
        Break(true);
    }

    private void Break(bool instant)
    {
        isBroken = true;
        sprite.enabled = false;
        knotCollider.enabled = false;
        if (door != null) door.Open(instant);

        foreach (GameObject item in removeOnBreak)
        {
            if (item != null) item.SetActive(false);
        }
    }

    private void SetBeacon(float progress)
    {
        if (beacon == null) return;

        beacon.intensity = beaconIntensity * progress;
        beacon.pointLightOuterRadius = beaconRadius * progress;
    }
}
