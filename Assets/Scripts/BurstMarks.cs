using System.Collections.Generic;
using UnityEngine;

// Tanda tetap di seluruh game: musuh yang bisa diledakkan sekarang bergaris tepi jingga, dan baranya berdenyut.
// Aturannya sama persis dengan KindlerStrike, jadi tanda ini tidak pernah berbohong.
public class BurstMarks : MonoBehaviour
{
    [SerializeField] private KindlerStrike player;
    [SerializeField] private CombatTuning tuning;
    [SerializeField] private LayerMask enemyLayer;

    [Header("Garis tepi")]
    [SerializeField] private Material outlineMaterial; // warna penuh, lihat EnemySprite.shader
    [SerializeField] private Color outlineColor = new Color(1f, 0.62f, 0.16f);

    [Header("Ikon Strike di atas musuh")]
    [SerializeField] private Material iconMaterial;

    [Header("Rumus yang muncul lagi")]
    [SerializeField] private BurstFormula reminder;
    [SerializeField] private int strikesBeforeReminder = 8;
    [SerializeField] private float fightGap = 5f;       // tidak memukul selama ini berarti pertarungannya selesai
    [SerializeField] private float reminderTime = 4f;
    [SerializeField] private float reminderHeight = 2.4f;

    // Lingkaran jarak nyala terlihat kalau ada sasaran sedekat ini dari baranya.
    private const float RingRange = 5f;
    private const float RingLight = 0.55f;

    private const float LineWidth = 1f / 32f;
    private static readonly Vector2[] Sides = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };

    private class Mark
    {
        public SpriteRenderer[] lines;
        public SpriteRenderer icon;
    }

    private readonly List<Mark> marks = new List<Mark>();
    private readonly List<SpriteRenderer> rings = new List<SpriteRenderer>();
    private Sprite ringPicture;
    private SpriteRenderer shotIcon; // di atas bara yang bisa dipukul sekarang
    private readonly List<Collider2D> ready = new List<Collider2D>();
    private Ignition ignition;
    private int strikes;
    private float lastStrikeTime;
    private float reminderTimer;
    private bool wasReminded; // satu kali untuk setiap pertarungan

    public int ReadyCount => ready.Count;
    public bool IsReminding => reminderTimer > 0f;

    private void Awake()
    {
        ignition = player.GetComponent<Ignition>();
        gameObject.AddComponent<BurstWords>().Setup(player, iconMaterial);
        ringPicture = DrawRing(tuning.igniteRadius);
        shotIcon = CreatePart("Shot Icon", iconMaterial);
        shotIcon.sortingOrder = 29;
        shotIcon.enabled = false;
    }

    private void OnEnable()
    {
        player.Hit += OnHit;
        ignition.Exploded += OnExploded;
    }

    private void OnDisable()
    {
        player.Hit -= OnHit;
        ignition.Exploded -= OnExploded;
    }

    private void OnExploded(Vector2 position, bool isHot)
    {
        strikes = 0;
        reminderTimer = 0f;
        GameSave.Data.bursts++; // ikut tersimpan di tungku berikutnya
    }

    private void OnHit(Vector2 position, bool isBurst)
    {
        // Satu pukulan ke beberapa musuh tetap dihitung satu.
        if (isBurst || Time.time == lastStrikeTime || !Enemy.AnyNear(position, new Vector2(4f, 4f))) return;

        if (Time.time - lastStrikeTime > fightGap)
        {
            strikes = 0;
            wasReminded = false;
        }

        lastStrikeTime = Time.time;
        strikes++;
        if (strikes < strikesBeforeReminder || wasReminded) return;

        wasReminded = true;
        reminderTimer = reminderTime;
    }

    // LateUpdate: setelah musuh dan bara bergerak, dan setelah gambar musuh berganti.
    private void LateUpdate()
    {
        FindReady();
        for (int i = 0; i < ready.Count; i++) Draw(TakeMark(i), ready[i]);
        for (int i = ready.Count; i < marks.Count; i++) Hide(marks[i]);
        DrawRings();
        DrawShotIcon();

        reminderTimer -= Time.deltaTime;
        reminder.Show(reminderTimer > 0f ? BurstFormula.Step.All : BurstFormula.Step.None);
        reminder.transform.position = ScreenEdge.KeepInside((Vector2)player.transform.position + Vector2.up * reminderHeight, reminder.HalfWidth);
    }

    private void FindReady()
    {
        ready.Clear();
        foreach (Ember ember in Ember.Active)
        {
            ember.IsReady = false;

            // Lingkarannya lebih besar dari jarak nyala, karena jarak dihitung dari tengah badan.
            foreach (Collider2D hit in Physics2D.OverlapCircleAll(ember.transform.position, tuning.igniteRadius, enemyLayer))
            {
                if (ready.Contains(hit) || !Ignition.CanBurst(hit)) continue;
                if (Ember.FindNearest(hit.bounds, tuning.igniteRadius, out _) == null) continue;
                ready.Add(hit);
            }
        }

        foreach (Collider2D hit in ready) Ember.FindNearest(hit.bounds, tuning.igniteRadius, out _).IsReady = true;
    }

    // Lingkaran putus-putus di sekitar bara: musuh yang masuk ke dalamnya bisa diledakkan.
    private void DrawRings()
    {
        int used = 0;
        foreach (Ember ember in Ember.Active)
        {
            if (ember.IsFlying || !HasTargetNear(ember.transform.position)) continue;

            if (used == rings.Count)
            {
                SpriteRenderer created = CreatePart("Ring", iconMaterial);
                created.sprite = ringPicture;
                created.sortingOrder = 1;
                rings.Add(created);
            }

            SpriteRenderer ring = rings[used++];
            ring.enabled = true;
            ring.transform.position = PixelArt.Snap(ember.transform.position, PixelArt.World);
            ring.color = new Color(outlineColor.r, outlineColor.g, outlineColor.b, ember.IsReady ? 1f : RingLight);
        }

        for (int i = used; i < rings.Count; i++) rings[i].enabled = false;
    }

    private bool HasTargetNear(Vector2 point)
    {
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(point, RingRange, enemyLayer))
        {
            if (Ignition.CanBurst(hit)) return true;
        }

        return false;
    }

    // Bara di depan Kindler juga bisa dipukul walaupun tidak ada musuh di dekatnya.
    private void DrawShotIcon()
    {
        Ember ember = ready.Count == 0 && !KindlerInput.IsBlocked ? player.EmberInReach : null;
        shotIcon.enabled = ember != null;
        if (ember == null) return;

        ember.IsReady = true;
        shotIcon.sprite = ButtonIcons.Get(GameAction.Strike, KindlerInput.Device);
        Vector2 place = (Vector2)ember.transform.position + new Vector2(-shotIcon.sprite.bounds.center.x, 0.5f);
        shotIcon.transform.position = PixelArt.Snap(place, PixelArt.World);
    }

    // Digambar sekali saat mulai, supaya ukurannya selalu sama dengan aturannya.
    private static Sprite DrawRing(float radius)
    {
        const int Dashes = 16;
        int pixels = Mathf.RoundToInt(radius * PixelArt.World);
        int size = pixels * 2 + 1;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        texture.SetPixels32(new Color32[size * size]);

        int steps = pixels * 8;
        for (int i = 0; i < steps; i++)
        {
            float turn = (float)i / steps;
            if (Mathf.Repeat(turn * Dashes, 1f) > 0.5f) continue;

            float angle = turn * Mathf.PI * 2f;
            texture.SetPixel(pixels + Mathf.RoundToInt(Mathf.Cos(angle) * pixels), pixels + Mathf.RoundToInt(Mathf.Sin(angle) * pixels), Color.white);
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, PixelArt.World);
    }

    private void Draw(Mark mark, Collider2D target)
    {
        // Yang digambar tepinya adalah gambar yang sedang tampil. Boss bertubuh banyak bagian hanya diberi ikon.
        EnemyVisual visual = target.GetComponentInChildren<EnemyVisual>();
        SpriteRenderer body = visual != null ? visual.GetComponent<SpriteRenderer>() : target.GetComponent<SpriteRenderer>();
        for (int i = 0; i < Sides.Length; i++)
        {
            SpriteRenderer line = mark.lines[i];
            line.enabled = body != null && body.enabled;
            if (!line.enabled) continue;

            line.sprite = body.sprite;
            line.flipX = body.flipX;
            line.sortingLayerID = body.sortingLayerID;
            line.sortingOrder = body.sortingOrder - 1;
            line.color = outlineColor;
            line.transform.SetPositionAndRotation(body.transform.position + (Vector3)(Sides[i] * LineWidth), body.transform.rotation);
            line.transform.localScale = body.transform.lossyScale;
        }

        mark.icon.enabled = true;
        mark.icon.sprite = ButtonIcons.Get(GameAction.Strike, KindlerInput.Device);
        Bounds picture = body != null ? body.bounds : target.bounds;
        float bob = Mathf.Repeat(Time.time, 0.6f) < 0.3f ? 0f : LineWidth * 2f;
        Vector2 place = PixelArt.Snap(new Vector2(target.bounds.center.x - mark.icon.sprite.bounds.center.x, picture.max.y + 0.15f + bob), PixelArt.World);
        mark.icon.transform.position = place;
    }

    private Mark TakeMark(int index)
    {
        if (index < marks.Count) return marks[index];

        var mark = new Mark { lines = new SpriteRenderer[Sides.Length], icon = CreatePart("Icon", iconMaterial) };
        mark.icon.sortingOrder = 29;
        for (int i = 0; i < Sides.Length; i++) mark.lines[i] = CreatePart("Outline", outlineMaterial);
        marks.Add(mark);
        return mark;
    }

    private SpriteRenderer CreatePart(string partName, Material material)
    {
        var part = new GameObject(partName).AddComponent<SpriteRenderer>();
        part.transform.SetParent(transform, false);
        part.sharedMaterial = material;
        return part;
    }

    private static void Hide(Mark mark)
    {
        mark.icon.enabled = false;
        foreach (SpriteRenderer line in mark.lines) line.enabled = false;
    }
}
