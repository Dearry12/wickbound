using UnityEngine;
using UnityEngine.Rendering.Universal;

// Api di Rest Brazier, suar, dan tungku. Hanya tampilan: terlihat selama cahayanya menyala.
[RequireComponent(typeof(SpriteRenderer))]
public class WorldFire : MonoBehaviour
{
    // Boleh kosong: api menyala selama objeknya aktif.
    [SerializeField] private Light2D source;
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float frameTime = 0.09f;

    private SpriteRenderer sprite;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        sprite.enabled = source == null || source.intensity > 0f;
        sprite.sprite = frames[(int)(Time.time / frameTime) % frames.Length];
    }
}
