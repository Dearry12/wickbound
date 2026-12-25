using System.Collections.Generic;
using UnityEngine;

// Semua yang terlihat dari Wickline, menurut urutan pertanyaan pemain:
// pelita mana yang terjangkau, mana yang terpilih, tombolnya apa, apakah sudah terpegang, dan kapan dilepas.
// Hanya membaca KindlerWickline, tidak mengubah gerakannya. Dibuat dan dipanggil oleh TraversalVisual.
public class WicklineVisual : MonoBehaviour
{
    // Jingga berarti milik pemain atau bisa dinyalakan. Yang di luar jangkauan sama warnanya, tetapi redup.
    private static readonly Color32 Warm = new Color32(0xFF, 0xB0, 0x3A, 255);
    private static readonly Color32 Bright = new Color32(0xFF, 0xDE, 0x8A, 255);
    private static readonly Color32 Faint = new Color32(0x8E, 0x52, 0x2C, 255);

    // Sumbu yang belum terbakar: dua untai yang dipilin.
    private static readonly Color StrandLight = new Color32(0xD9, 0xB0, 0x7C, 255);
    private static readonly Color StrandDark = new Color32(0x7E, 0x50, 0x34, 255);

    // Bagian yang sudah dilewati api: membara di dekat apinya, lalu menjadi arang.
    private static readonly Color BurningColor = new Color32(0xFF, 0xA0, 0x2E, 255);
    private static readonly Color CharredColor = new Color32(0x8A, 0x36, 0x16, 255);

    private static readonly string[] CornerShape = { "#####", "#....", "#....", "#....", "#...." };
    private static readonly string[] ReachShape = { "..#..", ".#.#.", "#...#", ".#.#.", "..#.." };
    private static readonly string[] FarShape = { ".#.", "#.#", ".#." };
    private static readonly string[] DotShape = { "##", "##" };
    private static readonly string[] BeadShape = { "..##", ".###", "###.", "##.." }; // miring, supaya berderet terlihat dipilin

    private const float FarReach = 1.6f;       // penanda redup tampil sampai sekian kali jangkauan tali
    private const float LampRise = 0.32f;      // tengah pelita beserta apinya, dari titik pegangnya
    private const float MarkerDrop = 0.85f;    // penanda kecil ada di bawah keranjang pelita
    private static readonly Vector2 LampFrame = new Vector2(0.72f, 0.9f);
    private static readonly Vector2 SmallFrame = new Vector2(0.45f, 0.45f);

    private const float BeadStep = 3f / 64f;
    private const float DotStep = 0.4f;
    private const float DotSpeed = 0.8f;
    private const float ShootTime = 0.07f;     // tali melesat ke jangkarnya
    private const float SnapTime = 0.18f;      // bingkai mengatup saat terpegang
    private const float MissTime = 0.28f;
    private const float MissLength = 1.4f;
    private const float FullTension = 13f;     // kecepatan ayunan saat talinya lurus dan bergetar
    private const float MaxSag = 0.55f;
    private const int ArcDots = 6;
    private const float ArcTime = 0.055f;
    private const int SparkCount = 8;

    // Musuh sedekat ini berarti sedang bertarung: hanya bingkai yang tersisa.
    private static readonly Vector2 FightRange = new Vector2(8f, 5f);

    private struct Spark
    {
        public Vector2 position;
        public Vector2 velocity;
        public float life;
    }

    private KindlerWickline wickline;
    private KindlerMovement movement;
    private Transform wickTip;
    private TraversalTuning tuning;
    private Material material;
    private Sprite[] flame;
    private StoryGuide guide;

    private Sprite corner;
    private Sprite cornerBright;
    private Sprite reachMark;
    private Sprite farMark;
    private Sprite farMarkBright;
    private Sprite dot;
    private Sprite bead;
    private readonly SpriteRenderer[] corners = new SpriteRenderer[4];
    private readonly List<SpriteRenderer> marks = new List<SpriteRenderer>();
    private readonly List<SpriteRenderer> dots = new List<SpriteRenderer>();
    private readonly List<SpriteRenderer> beads = new List<SpriteRenderer>();
    private readonly SpriteRenderer[] sparkParts = new SpriteRenderer[SparkCount];
    private readonly Spark[] sparks = new Spark[SparkCount];
    private SpriteRenderer lineFlame;
    private SpriteRenderer button;
    private SpriteRenderer letGo;

    private int usedDots;
    private int usedBeads;
    private int nextSpark;
    private float sparkTimer;
    private float lineTime;
    private float missTimer;
    private float focus;            // 0 terbuka lebar, 1 mengatup
    private Component lastAim;
    private Vector2 missDirection;
    private int swings;             // ayunan yang sudah dilepas pada saat yang baik
    private bool wasGood;

    // Dibaca oleh uji.
    public bool IsCueShown { get; private set; }

    public void Setup(KindlerWickline line, Transform tip, TraversalTuning values, Material spriteMaterial, Sprite[] smallFlame, StoryGuide storyGuide)
    {
        wickline = line;
        movement = line.GetComponent<KindlerMovement>();
        wickTip = tip;
        tuning = values;
        material = spriteMaterial;
        flame = smallFlame;
        guide = storyGuide;

        var topLeft = new Vector2(1.5f / 7f, 5.5f / 7f); // di sudut hurufnya, bukan di garis tepinya
        corner = PixelShape.Draw(CornerShape, Warm, PixelArt.World, topLeft);
        cornerBright = PixelShape.Draw(CornerShape, Bright, PixelArt.World, topLeft);
        reachMark = PixelShape.Draw(ReachShape, Warm, PixelArt.World, Vector2.one * 0.5f);
        farMark = PixelShape.Draw(FarShape, Faint, PixelArt.World, Vector2.one * 0.5f);
        farMarkBright = PixelShape.Draw(FarShape, Warm, PixelArt.World, Vector2.one * 0.5f);
        dot = PixelShape.Draw(DotShape, Color.white, PixelArt.Detail, Vector2.one * 0.5f, false);
        bead = PixelShape.Draw(BeadShape, Color.white, PixelArt.Detail, Vector2.one * 0.5f, false);

        for (int i = 0; i < corners.Length; i++)
        {
            corners[i] = CreatePart("Corner", 28);
            corners[i].flipX = i % 2 == 1;
            corners[i].flipY = i >= 2;
        }

        for (int i = 0; i < SparkCount; i++)
        {
            sparkParts[i] = CreatePart("Spark", 16);
            sparkParts[i].sprite = dot;
        }

        lineFlame = CreatePart("Line Flame", 15);
        button = CreatePart("Button", 30);
        letGo = CreatePart("Let Go", 30);
        letGo.sprite = PixelText.Get(GameText.Get(TextId.LetGo), TextLook.Story);

        wickline.Thrown += OnThrown;
        wickline.Released += OnReleased;
        wickline.Missed += OnMissed;
    }

    private void OnDestroy()
    {
        if (wickline == null) return;

        wickline.Thrown -= OnThrown;
        wickline.Released -= OnReleased;
        wickline.Missed -= OnMissed;
    }

    private void OnThrown()
    {
        lineTime = 0f;
        missTimer = 0f;
        wasGood = false;
    }

    private void OnReleased()
    {
        if (wasGood) swings++;
    }

    private void OnMissed()
    {
        missTimer = MissTime;
        Vector2 aim = KindlerInput.Aim;
        missDirection = aim != Vector2.zero ? aim : new Vector2(movement.Facing, 1.2f).normalized;
    }

    // Dipanggil setelah semua gerakan dan kamera di frame ini selesai.
    public void Show()
    {
        usedDots = 0;
        usedBeads = 0;
        missTimer -= Time.deltaTime;
        lineTime += Time.deltaTime;

        bool isHidden = KindlerInput.IsBlocked || KindlerInput.IsChoosing;
        bool isFighting = Enemy.AnyNear(movement.transform.position, FightRange);

        ShowMarks(isHidden || isFighting);
        ShowTarget(isHidden, isFighting);
        ShowRope();
        ShowCue(isHidden);
        MoveSparks();

        HideFrom(dots, usedDots);
        HideFrom(beads, usedBeads);
    }

    // Pelita lain: tanda kecil kalau terjangkau, lebih kecil dan redup kalau terlalu jauh atau terhalang.
    private void ShowMarks(bool isHidden)
    {
        int used = 0;
        Vector2 center = movement.transform.position;
        Component chosen = wickline.IsOnLine ? wickline.HeldSource : wickline.AimSource;

        foreach (WickAnchor anchor in WickAnchor.All)
        {
            if (isHidden) break;

            Vector2 place = anchor.transform.position;
            if (anchor == chosen || !anchor.IsLit || Vector2.Distance(place, center) > tuning.lineReach * FarReach) continue;

            if (used == marks.Count) marks.Add(CreatePart("Mark", 27));
            SpriteRenderer mark = marks[used++];
            mark.enabled = true;

            // Tombolnya ditekan tetapi tidak ada yang terjangkau: yang terlalu jauh berkedip sebentar.
            bool isBlinking = missTimer > 0f && Mathf.Repeat(missTimer, 0.14f) > 0.07f;
            mark.sprite = wickline.CanReach(place) ? reachMark : isBlinking ? farMarkBright : farMark;
            mark.transform.position = PixelArt.Snap(place + Vector2.down * MarkerDrop, PixelArt.World);
        }

        HideFrom(marks, used);
    }

    // Bingkai di jangkar yang terpilih atau terpegang, tombolnya di sebelahnya, dan titik-titik dari kepala Kindler.
    private void ShowTarget(bool isHidden, bool isFighting)
    {
        bool isHeld = wickline.IsOnLine;
        bool isShown = !isHidden && (isHeld || wickline.HasAim);
        Component source = isHeld ? wickline.HeldSource : wickline.AimSource;
        if (source != lastAim && !isHeld) focus = 0f;
        lastAim = source;
        focus = Mathf.MoveTowards(focus, 1f, Time.deltaTime * 8f);

        foreach (SpriteRenderer part in corners) part.enabled = isShown;
        button.enabled = false;
        if (!isShown) return;

        bool isLamp = source is WickAnchor;
        Vector2 grip = isHeld ? wickline.AnchorPosition : wickline.AimPosition;
        Vector2 center = isLamp ? grip + Vector2.up * LampRise : grip;
        Vector2 size = isLamp ? LampFrame : SmallFrame;

        // Terpilih: mengecil ke tempatnya. Terpegang: mengatup sesaat dengan warna terang.
        bool isSnapping = isHeld && lineTime < SnapTime;
        float spread = isSnapping ? -0.12f : (1f - focus) * 0.35f;
        for (int i = 0; i < corners.Length; i++)
        {
            var side = new Vector2(i % 2 == 0 ? -1f : 1f, i < 2 ? 1f : -1f);
            corners[i].sprite = isSnapping ? cornerBright : corner;
            corners[i].transform.position = PixelArt.Snap(center + side * (size + Vector2.one * spread), PixelArt.World);
        }

        if (isHeld) return;

        // Di dekat musuh cukup bingkainya, supaya aba-aba serangannya tidak tertutup.
        if (isFighting) return;

        if (isLamp || source is Fuse) ShowPreview(center, size);
        if ((isLamp || wickline.Uses < tuning.markerButtonUses) && !IsTeachingOther()) ShowButton(center, size);
    }

    private void ShowPreview(Vector2 center, Vector2 size)
    {
        Vector2 head = wickTip.position;
        Vector2 toTarget = center - head;
        float end = toTarget.magnitude - size.y - 0.1f;
        Vector2 direction = toTarget.normalized;

        // Bergerak pelan ke arah jangkarnya.
        for (float along = 0.35f + Mathf.Repeat(Time.time * DotSpeed, DotStep); along < end; along += DotStep)
        {
            PlaceDot(head + direction * along, new Color(1f, 0.69f, 0.23f, 0.8f), 2f);
        }
    }

    // Di sisi yang jauh dari Kindler, jadi tidak menutup titik-titiknya. Tetap di dalam layar.
    private void ShowButton(Vector2 center, Vector2 size)
    {
        button.enabled = true;
        button.sprite = ButtonIcons.Get(GameAction.Line, KindlerInput.Device);

        Bounds picture = button.sprite.bounds;
        float side = center.x >= movement.transform.position.x ? 1f : -1f;
        Camera view = Camera.main;
        float room = view.orthographicSize * view.aspect - picture.size.x - 0.2f;
        float far = center.x + side * (size.x + 0.2f + picture.extents.x);
        if (Mathf.Abs(far - view.transform.position.x) > room) side = -side;

        Vector2 middle = center + Vector2.right * (side * (size.x + 0.2f + picture.extents.x));
        button.transform.position = PixelArt.Snap(middle - (Vector2)picture.center, PixelArt.World);
    }

    private void ShowRope()
    {
        lineFlame.enabled = wickline.IsOnLine;
        Vector2 head = wickTip.position;

        if (!wickline.IsOnLine)
        {
            if (missTimer > 0f) ShowMiss(head);
            return;
        }

        Vector2 anchor = wickline.AnchorPosition;
        float tension = wickline.IsPulling ? 1f : Mathf.Clamp01(movement.Velocity.magnitude / FullTension);
        float reach = Mathf.Clamp01(lineTime / ShootTime);
        Vector2 end = Vector2.Lerp(head, anchor, reach);
        float sag = MaxSag * (1f - tension) * reach;

        // Tegang: talinya bergetar satu piksel.
        float shiver = tension > 0.8f && Mathf.Repeat(Time.time, 0.08f) < 0.04f ? 1f / PixelArt.Detail : 0f;

        // Dari jangkar ke kepala: arang, api yang merambat, lalu sumbu yang masih utuh.
        DrawRope(end, head, sag, shiver, reach < 1f ? 0f : wickline.Burned, tension);

        Vector2 burning = RopePoint(end, head, sag, wickline.Burned);
        lineFlame.sprite = flame[(int)(Time.time / 0.07f) % 4];
        lineFlame.transform.position = PixelArt.Snap(burning);
        if (reach < 1f) return;

        sparkTimer -= Time.deltaTime;
        if (sparkTimer > 0f) return;

        sparkTimer = Mathf.Lerp(0.16f, 0.07f, tension);
        AddSpark(burning);
    }

    // Tidak ada yang terjangkau: sumbunya terulur pendek, lalu terkulai.
    private void ShowMiss(Vector2 head)
    {
        float progress = 1f - missTimer / MissTime;
        float length = MissLength * Mathf.Sin(progress * Mathf.PI);
        DrawRope(head + missDirection * length, head, -progress * 0.5f, 0f, 0f, 0f);
    }

    private static Vector2 RopePoint(Vector2 from, Vector2 to, float sag, float along)
    {
        return Vector2.Lerp(from, to, along) + Vector2.down * (4f * sag * along * (1f - along));
    }

    private void DrawRope(Vector2 from, Vector2 to, float sag, float shiver, float burned, float tension)
    {
        int count = Mathf.Max(1, Mathf.CeilToInt((Vector2.Distance(from, to) + Mathf.Abs(sag)) / BeadStep));
        for (int i = 0; i <= count; i++)
        {
            float along = (float)i / count;
            Vector2 point = RopePoint(from, to, sag, along);
            point.y += Mathf.Sin(along * Mathf.PI) > 0.5f ? shiver : 0f;

            if (usedBeads == beads.Count)
            {
                beads.Add(CreatePart("Bead", 12));
                beads[usedBeads].sprite = bead;
            }

            // Dua butir terang lalu dua gelap: pilinannya.
            bool isLight = i / 2 % 2 == 0;
            Color color;
            if (along < burned) color = Color.Lerp(CharredColor, BurningColor, 1f - Mathf.Clamp01((burned - along) * 4f)) * (isLight ? 1f : 0.75f);
            else color = Color.Lerp(isLight ? StrandLight : StrandDark, StrandLight, tension * 0.35f);
            color.a = 1f;

            SpriteRenderer part = beads[usedBeads++];
            part.enabled = true;
            part.color = color;
            part.transform.position = PixelArt.Snap(point);
        }
    }

    // Saat yang baik untuk melepas: titik-titik terang menunjukkan ke mana Kindler akan terlontar.
    private void ShowCue(bool isHidden)
    {
        IsCueShown = wickline.IsGoodRelease;
        wasGood = IsCueShown;
        bool isShown = IsCueShown && !isHidden;
        letGo.enabled = isShown && swings < tuning.letGoUses;
        if (!isShown) return;

        Vector2 center = movement.transform.position;
        Vector2 velocity = wickline.LaunchVelocity;
        for (int i = 0; i < ArcDots; i++)
        {
            float time = ArcTime * (i + 1.6f);
            Vector2 point = center + velocity * time + Vector2.down * (0.5f * movement.Gravity * time * time);
            PlaceDot(point, new Color(1f, 0.87f, 0.54f, 1f - i * 0.12f), 2f);
        }

        if (letGo.enabled) letGo.transform.position = ScreenEdge.KeepInside(center + Vector2.down * 1.5f, letGo.sprite.bounds.extents.x);
    }

    private void PlaceDot(Vector2 point, Color color, float size = 1f)
    {
        if (usedDots == dots.Count)
        {
            dots.Add(CreatePart("Dot", 11));
            dots[usedDots].sprite = dot;
        }

        SpriteRenderer part = dots[usedDots++];
        part.enabled = true;
        part.color = color;
        part.transform.localScale = Vector3.one * size;
        part.transform.position = PixelArt.Snap(point);
    }

    private void AddSpark(Vector2 from)
    {
        var velocity = new Vector2(Random.Range(-1.2f, 1.2f), Random.Range(0.5f, 2f));
        sparks[nextSpark] = new Spark { position = from, velocity = velocity, life = 0.35f };
        nextSpark = (nextSpark + 1) % SparkCount;
    }

    private void MoveSparks()
    {
        for (int i = 0; i < SparkCount; i++)
        {
            sparks[i].life -= Time.deltaTime;
            sparkParts[i].enabled = sparks[i].life > 0f;
            if (!sparkParts[i].enabled) continue;

            sparks[i].velocity += Vector2.down * (9f * Time.deltaTime);
            sparks[i].position += sparks[i].velocity * Time.deltaTime;
            sparkParts[i].transform.position = PixelArt.Snap(sparks[i].position);
            sparkParts[i].color = Color.Lerp(CharredColor, BurningColor, sparks[i].life / 0.25f);
        }
    }

    // Satu petunjuk pada satu waktu: tombol di jangkar mengalah kepada pelajaran yang sedang tampil.
    private bool IsTeachingOther()
    {
        StoryHint hint = guide != null ? guide.Current : null;
        return hint != null && hint.HasAction && hint.Lesson != Lesson.Wickline;
    }

    private static void HideFrom(List<SpriteRenderer> parts, int first)
    {
        for (int i = first; i < parts.Count; i++) parts[i].enabled = false;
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
