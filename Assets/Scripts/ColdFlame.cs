using System;
using UnityEngine;

// Senjata yang ditinggalkan The First Taper. Api dinginnya membesar sebagai aba-aba, lalu meletus.
[RequireComponent(typeof(SpriteRenderer))]
public class ColdFlame : MonoBehaviour
{
    [SerializeField] private float warnTime = 1f;
    [SerializeField] private float blastTime = 0.15f;
    [SerializeField] private float radius = 1.7f;
    [SerializeField] private SpriteRenderer ring;
    [SerializeField] private Sprite[] frames;

    private static readonly Color Cold = new Color(0.42f, 0.48f, 0.55f);
    private static readonly Color Danger = new Color(0.85f, 0.87f, 0.89f);

    private SpriteRenderer sprite;
    private LayerMask playerLayer;
    private KindlerHealth target;
    private float time;

    public void Begin(KindlerHealth newTarget, LayerMask players)
    {
        target = newTarget;
        playerLayer = players;
    }

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        ring.transform.localScale = Vector3.zero;
    }

    private void Update()
    {
        time += Time.deltaTime;
        float warned = Mathf.Clamp01(time / warnTime);
        bool isBlast = time >= warnTime;

        sprite.sprite = frames[(int)(time / 0.08f) % frames.Length];
        sprite.color = Color.Lerp(Cold, Danger, warned);
        transform.localScale = Vector3.one * (isBlast ? 2.4f : Mathf.Lerp(0.8f, 1.6f, warned));

        // Lingkarannya menunjukkan sejauh apa letusannya nanti.
        float size = radius * 2f / ring.sprite.bounds.size.x / transform.localScale.x;
        ring.transform.localScale = Vector3.one * size * Mathf.Lerp(0.4f, 1f, warned);
        ring.color = new Color(Danger.r, Danger.g, Danger.b, isBlast ? 0.9f : 0.15f + 0.4f * warned);

        if (isBlast) Hit();
        if (time >= warnTime + blastTime) Destroy(gameObject);
    }

    private void Hit()
    {
        if (Physics2D.OverlapCircle(transform.position, radius, playerLayer) == null) return;
        target.TryTakeHit(Mathf.Sign(target.transform.position.x - transform.position.x));
    }
}
