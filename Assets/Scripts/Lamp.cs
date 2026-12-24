using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Pelita di dinding arena The Snuffer. Hanya Ignition Burst yang bisa menyalakannya.
[RequireComponent(typeof(Light2D), typeof(Collider2D))]
public class Lamp : MonoBehaviour, IStrikeTarget
{
    // Sisa bara di sumbunya, supaya pelita yang padam tetap bisa dicari dalam gelap.
    [SerializeField] private SpriteRenderer smolder;

    [SerializeField] private float litRadius = 5f;
    [SerializeField] private float litIntensity = 1f;
    [SerializeField] private float fadeTime = 0.3f;

    // Didengarkan oleh suara.
    public event Action Lit;
    public event Action WentOut;

    public bool IsLit { get; private set; } = true;

    private Light2D fire;
    private Collider2D hitbox;
    private float glow = 1f; // 0 padam, 1 menyala penuh

    private void Awake()
    {
        fire = GetComponent<Light2D>();
        hitbox = GetComponent<Collider2D>();
        Show();
    }

    private void Update()
    {
        glow = Mathf.MoveTowards(glow, IsLit ? 1f : 0f, Time.deltaTime / fadeTime);
        Show();
    }

    // Strike biasa tidak menyalakannya, tetapi tetap memulihkan Wick seperti pukulan lain.
    public bool TakeHit(int damage, float direction, float knockbackDistance, bool isBurst, HitKind kind = HitKind.Strike)
    {
        if (IsLit || !isBurst) return false;

        IsLit = true;
        Show();
        Lit?.Invoke();
        return true;
    }

    public void PutOut()
    {
        if (!IsLit) return;

        IsLit = false;
        Show();
        WentOut?.Invoke();
    }

    // Kembali seperti awal, tanpa suara.
    public void Restore()
    {
        IsLit = true;
        Show();
    }

    private void Show()
    {
        fire.intensity = litIntensity * glow;
        fire.pointLightOuterRadius = litRadius * glow;
        smolder.enabled = !IsLit;

        // Pelita yang sudah menyala tidak menghalangi Strike dan bara ke The Snuffer.
        hitbox.enabled = !IsLit;
    }
}
