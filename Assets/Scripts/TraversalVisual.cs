using UnityEngine;

// Gambar untuk Melt dan Fuse Ride. Hanya membaca, tidak mengubah gerakannya.
// Tali dan penanda Wickline digambar oleh WicklineVisual.
public class TraversalVisual : MonoBehaviour
{
    [SerializeField] private TraversalTuning tuning;
    [SerializeField] private KindlerMelt melt;
    [SerializeField] private KindlerWickline wickline;
    [SerializeField] private KindlerFuse fuse;
    [SerializeField] private Transform visual;   // gambar Kindler yang biasa
    [SerializeField] private Transform wickTip;  // api di kepalanya, pangkal tali
    [SerializeField] private Material material;
    [SerializeField] private StoryGuide guide;   // boleh kosong

    [Header("Gambar")]
    [SerializeField] private Sprite[] puddle;    // dua frame menyusut, lalu empat frame meluncur
    [SerializeField] private Sprite[] smallFlame;
    [SerializeField] private Sprite[] largeFlame;

    private const float FrameTime = 0.07f;
    private const float FloorOffset = 0.7f; // dari tengah Kindler ke kakinya
    private const int TrailLength = 12;
    private const float TrailTime = 0.018f;

    private KindlerMovement movement;
    private SpriteRenderer[] parts;
    private SpriteRenderer pool;
    private SpriteRenderer flame;
    private WicklineVisual rope;
    private SpriteRenderer[] trail;
    private readonly Vector2[] history = new Vector2[TrailLength];
    private float historyTimer;
    private float meltTime;

    private void Awake()
    {
        movement = melt.GetComponent<KindlerMovement>();
        parts = visual.GetComponentsInChildren<SpriteRenderer>(true);
        pool = CreatePart("Puddle", 10);
        flame = CreatePart("Flame", 14);
        rope = gameObject.AddComponent<WicklineVisual>();
        rope.Setup(wickline, wickTip, tuning, material, smallFlame, guide);
        trail = new SpriteRenderer[TrailLength];
        for (int i = 0; i < TrailLength; i++) trail[i] = CreatePart("Trail", 13 - i / 5);
    }

    // Setelah semua gerakan dan kamera di frame ini selesai.
    private void LateUpdate()
    {
        // forceRenderingOff, bukan enabled: enabled milik script gambar yang lain.
        bool isHidden = melt.IsMelted || fuse.IsRiding;
        foreach (SpriteRenderer part in parts) part.forceRenderingOff = isHidden;

        ShowPuddle();
        ShowFireball();
        rope.Show();
        flame.enabled = isHidden;
    }

    private static Sprite Frame(Sprite[] frames, int from, int count)
    {
        return frames[from + (int)(Time.time / FrameTime) % count];
    }

    private void ShowPuddle()
    {
        pool.enabled = melt.IsMelted;
        meltTime = melt.IsMelted ? meltTime + Time.deltaTime : 0f;
        if (!melt.IsMelted) return;

        int shrinking = (int)(meltTime / FrameTime);
        pool.sprite = shrinking < 2 ? puddle[shrinking] : Frame(puddle, 2, 4);
        pool.flipX = movement.Facing < 0f;

        Vector2 feet = (Vector2)movement.transform.position + Vector2.down * FloorOffset;
        pool.transform.position = PixelArt.Snap(feet);

        // Empat frame terakhir condong ke belakang.
        flame.sprite = Frame(smallFlame, 4, 4);
        flame.flipX = movement.Facing < 0f;
        flame.transform.rotation = Quaternion.identity;
        flame.transform.position = PixelArt.Snap(feet + new Vector2(movement.Facing * 0.1f, 0.14f));
    }

    private void ShowFireball()
    {
        Vector2 center = movement.transform.position;
        foreach (SpriteRenderer part in trail) part.enabled = fuse.IsRiding;
        if (!fuse.IsRiding)
        {
            for (int i = 0; i < TrailLength; i++) history[i] = center;
            return;
        }

        historyTimer += Time.deltaTime;
        while (historyTimer >= TrailTime)
        {
            historyTimer -= TrailTime;
            for (int i = TrailLength - 1; i > 0; i--) history[i] = history[i - 1];
            history[0] = center;
        }

        // Ujung apinya tertinggal di belakang.
        Vector2 back = -fuse.Direction;
        Quaternion turn = Quaternion.FromToRotation(Vector3.up, back);
        flame.sprite = Frame(largeFlame, 0, 4);
        flame.flipX = false;
        flame.transform.rotation = turn;
        flame.transform.position = PixelArt.Snap(center - back * 0.2f);

        for (int i = 0; i < TrailLength; i++)
        {
            trail[i].sprite = Frame(i < 5 ? largeFlame : smallFlame, 0, 4);
            trail[i].transform.position = PixelArt.Snap(history[i]);
            trail[i].transform.rotation = turn;
            trail[i].color = new Color(1f, 0.9f, 0.75f, 0.75f - i * 0.055f);
        }
    }

    private SpriteRenderer CreatePart(string partName, int order)
    {
        var part = new GameObject(partName).AddComponent<SpriteRenderer>();
        part.transform.SetParent(transform, false);
        part.sharedMaterial = material;
        part.sortingOrder = order;
        part.enabled = false;
        return part;
    }
}
