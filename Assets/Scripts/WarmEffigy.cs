using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Warga beku di tempat tersembunyi. Bisa dihangatkan, dan ikut bangun di akhir cerita.
[RequireComponent(typeof(SpriteRenderer))]
public class WarmEffigy : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private InteractPrompt prompt;
    [SerializeField] private Light2D glow;
    [SerializeField] private float range = 1.8f;
    [SerializeField] private float warmTime = 1.5f;
    [SerializeField] private float glowIntensity = 0.7f;
    [SerializeField] private Color warmColor = new Color(0.96f, 0.72f, 0.42f);
    [SerializeField] private Sound warmSound;

    // Didengarkan oleh simpanan.
    public event Action Warmed;

    public bool IsWarm { get; private set; }

    private SpriteRenderer sprite;
    private Color coldColor;
    private float progress;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        coldColor = sprite.color;
        glow.intensity = 0f;
    }

    private void Update()
    {
        bool isNear = !IsWarm && Vector2.Distance(transform.position, player.position) <= range;
        prompt.Show(isNear && !PowerMoment.IsShowing && !KindlerInput.IsBlocked);

        if (isNear && KindlerInput.InteractPressed)
        {
            IsWarm = true;
            AudioManager.Play(warmSound);
            Warmed?.Invoke();
        }

        progress = Mathf.MoveTowards(progress, IsWarm ? 1f : 0f, Time.deltaTime / warmTime);
        sprite.color = Color.Lerp(coldColor, warmColor, progress);
        glow.intensity = glowIntensity * progress;
    }

    // Sudah dihangatkan di permainan sebelumnya.
    public void Restore()
    {
        IsWarm = true;
        progress = 1f;
    }
}
