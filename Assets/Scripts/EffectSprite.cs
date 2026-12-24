using UnityEngine;

// Satu efek yang sedang diputar. Dibuat dan dipakai ulang oleh EffectPlayer.
[RequireComponent(typeof(SpriteRenderer))]
public class EffectSprite : MonoBehaviour
{
    private const float PixelsPerUnit = 32f;

    private SpriteRenderer sprite;
    private EffectSheet sheet;
    private Transform follow;
    private Vector2 position;
    private float time;

    public bool IsPlaying => sheet != null;

    // Dibaca oleh uji dan penyetelan.
    public string SheetName => sheet != null ? sheet.name : "";

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        sprite.enabled = false;
    }

    public void SetMaterial(Material material)
    {
        sprite.sharedMaterial = material;
    }

    public void Begin(EffectSheet newSheet, Vector2 newPosition, float facing, Transform target, float angle, float startTime)
    {
        sheet = newSheet;
        position = newPosition;
        follow = target;
        time = startTime;
        sprite.flipX = facing < 0f; // Dibalik terhadap pivot, bukan tengah gambar.
        sprite.sortingOrder = sheet.sortingOrder;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
        sprite.color = Color.white;
        sprite.enabled = true;
        Show();
    }

    // Hanya untuk putaran ini. Begin mengembalikannya ke warna asli.
    public void Tint(Color color)
    {
        sprite.color = color;
    }

    public void Stop()
    {
        sheet = null;
        follow = null;
        sprite.enabled = false;
    }

    // Setelah semua Update, supaya efek menempel di posisi terbaru yang diikutinya.
    private void LateUpdate()
    {
        if (!IsPlaying) return;

        time += sheet.useRealTime ? Time.unscaledDeltaTime : Time.deltaTime;
        Show();
    }

    private void Show()
    {
        int frame = Mathf.FloorToInt(time * sheet.fps);

        if (frame >= sheet.frames.Length)
        {
            if (sheet.loopFrom < 0)
            {
                Stop();
                return;
            }

            int loopLength = sheet.frames.Length - sheet.loopFrom;
            frame = sheet.loopFrom + (frame - sheet.loopFrom) % loopLength;
        }

        sprite.sprite = sheet.frames[frame];

        // Dibulatkan ke piksel, supaya gambar tidak bergetar.
        Vector2 point = follow != null ? (Vector2)follow.position : position;
        point.x = Mathf.Round(point.x * PixelsPerUnit) / PixelsPerUnit;
        point.y = Mathf.Round(point.y * PixelsPerUnit) / PixelsPerUnit;
        transform.position = point;
    }
}
