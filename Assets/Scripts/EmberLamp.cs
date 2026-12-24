using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Pelita dingin di dalam menara. Menyala oleh bara apa pun yang menyentuhnya, atau oleh Ignition Burst.
// Selama menyala, Wickline bisa memegangnya.
[RequireComponent(typeof(Light2D), typeof(WickAnchor), typeof(Collider2D))]
public class EmberLamp : MonoBehaviour, IStrikeTarget
{
    [SerializeField] private bool startsLit;
    [SerializeField] private float burnTime; // 0: tidak pernah padam lagi
    [SerializeField] private float emberReach = 0.9f; // dari tepi keranjangnya
    [SerializeField] private float litRadius = 6f;
    [SerializeField] private float litIntensity = 1f;
    [SerializeField] private float fadeTime = 0.3f;
    [SerializeField] private Sound litSound;

    [Header("Pelajaran yang selesai saat menyala")]
    [SerializeField] private LessonLog log; // boleh kosong
    [SerializeField] private Lesson lesson;

    // true kalau dinyalakan oleh Burst.
    public event Action<bool> Lit;

    public bool IsLit { get; private set; }

    private Light2D fire;
    private WickAnchor anchor;
    private Collider2D basket;
    private float glow;
    private float burnTimer;
    private bool staysLit;

    private void Awake()
    {
        fire = GetComponent<Light2D>();
        anchor = GetComponent<WickAnchor>();
        basket = GetComponent<Collider2D>();
        IsLit = startsLit;
        staysLit = startsLit || burnTime <= 0f;
        glow = IsLit ? 1f : 0f;
        Show();
    }

    private void Update()
    {
        if (!IsLit && TouchesEmber()) LightUp(false);
        else if (IsLit && !staysLit)
        {
            burnTimer -= Time.deltaTime;
            if (burnTimer <= 0f) IsLit = false;
        }

        glow = Mathf.MoveTowards(glow, IsLit ? 1f : 0f, Time.deltaTime / fadeTime);
        Show();
    }

    private bool TouchesEmber()
    {
        foreach (Ember ember in Ember.Active)
        {
            if (IsNear(ember.transform.position)) return true;
        }

        foreach (ThrownEmber thrown in ThrownEmber.Active)
        {
            if (IsNear(thrown.transform.position)) return true;
        }

        return false;
    }

    private bool IsNear(Vector2 point) => Vector2.Distance(basket.ClosestPoint(point), point) <= emberReach;

    public bool TakeHit(int damage, float direction, float knockbackDistance, bool isBurst, HitKind kind = HitKind.Strike)
    {
        if (!isBurst) return false;

        LightUp(true);
        return true;
    }

    public void KeepLit()
    {
        staysLit = true;
    }

    // Kembali seperti awal, tanpa suara.
    public void Restore()
    {
        IsLit = startsLit;
    }

    private void LightUp(bool byBurst)
    {
        burnTimer = burnTime;
        if (IsLit) return;

        IsLit = true;
        AudioManager.Play(litSound);
        if (log != null) log.Finish(lesson);
        Lit?.Invoke(byBurst);
    }

    // Yang hampir habis mengecil lebih dulu, jadi sisa waktunya terlihat.
    private void Show()
    {
        float left = staysLit || !IsLit ? 1f : Mathf.Lerp(0.45f, 1f, burnTimer / burnTime);
        fire.intensity = litIntensity * glow * left;
        fire.pointLightOuterRadius = litRadius * glow * left;
        anchor.IsOut = !IsLit;
    }
}
