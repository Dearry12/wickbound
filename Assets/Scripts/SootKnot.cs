using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Gumpalan jelaga yang menutup jalan. Bisa dipukul, tetapi hanya pecah oleh Ignition Burst.
[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class SootKnot : MonoBehaviour, IStrikeTarget
{
    [Header("Yang terjadi saat pecah")]
    [SerializeField] private GameObject[] removeOnBreak;
    [SerializeField] private Light2D beacon;
    [SerializeField] private float beaconRadius = 8f;
    [SerializeField] private float beaconIntensity = 1f;
    [SerializeField] private float lightUpTime = 0.8f;

    [Header("Tampilan")]
    [SerializeField] private float flashDuration = 0.12f;
    [SerializeField] private Color hitColor = new Color(0.71f, 0.27f, 0.11f);

    // Didengarkan oleh suara.
    public event Action Broken;
    public event Action Resisted; // Strike biasa tidak mempan

    // Dibaca oleh simpanan.
    public bool IsBroken => isBroken;

    private SpriteRenderer sprite;
    private Collider2D knotCollider;
    private Color normalColor;
    private float flashTimer;
    private float lightTimer;
    private bool isBroken;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        knotCollider = GetComponent<Collider2D>();
        normalColor = sprite.color;
        SetBeacon(0f);
    }

    private void Update()
    {
        if (isBroken)
        {
            if (lightTimer >= lightUpTime) return;

            lightTimer += Time.deltaTime;
            SetBeacon(Mathf.Clamp(lightTimer / lightUpTime, 0f, 1f));
            return;
        }

        flashTimer -= Time.deltaTime;
        sprite.color = flashTimer > 0f ? hitColor : normalColor;
    }

    // Strike biasa hanya membuatnya membara sesaat: petunjuk bahwa ia butuh api yang lebih besar.
    public void TakeHit(int damage, float direction, float knockbackDistance, bool isBurst)
    {
        if (isBroken) return;

        flashTimer = flashDuration;
        if (!isBurst)
        {
            Resisted?.Invoke();
            return;
        }

        Break();
        Broken?.Invoke();
    }

    // Sudah dipecahkan di permainan sebelumnya: jalan terbuka tanpa suara.
    public void RestoreBroken()
    {
        Break();
    }

    private void Break()
    {
        isBroken = true;
        sprite.enabled = false;
        knotCollider.enabled = false;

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
