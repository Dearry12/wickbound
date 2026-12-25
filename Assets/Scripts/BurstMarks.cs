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
    [SerializeField] private int burstsUntilKnown = 10; // setelah sekian Burst ikonnya tidak perlu lagi

    [Header("Rumus yang muncul lagi")]
    [SerializeField] private BurstFormula reminder;
    [SerializeField] private int strikesBeforeReminder = 8;
    [SerializeField] private float fightGap = 5f;       // tidak memukul selama ini berarti pertarungannya selesai
    [SerializeField] private float reminderTime = 4f;
    [SerializeField] private float reminderHeight = 2.4f;

    private const float LineWidth = 1f / 32f;
    private static readonly Vector2[] Sides = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };

    private class Mark
    {
        public SpriteRenderer[] lines;
        public SpriteRenderer icon;
    }

    private readonly List<Mark> marks = new List<Mark>();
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
        if (GameSave.Data.bursts >= burstsUntilKnown) return;

        GameSave.Data.bursts++;
        if (GameSave.IsTracking) GameSave.Write();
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
                if (ready.Contains(hit) || !CanBurst(hit)) continue;
                if (Ember.FindNearest(hit.bounds, tuning.igniteRadius, out _) == null) continue;
                ready.Add(hit);
            }
        }

        foreach (Collider2D hit in ready) Ember.FindNearest(hit.bounds, tuning.igniteRadius, out _).IsReady = true;
    }

    private static bool CanBurst(Collider2D hit)
    {
        if (!hit.TryGetComponent(out IStrikeTarget target) || target is CinderBlob) return false;
        if (target is Lamp lamp) return !lamp.IsLit;
        if (target is EmberLamp emberLamp) return !emberLamp.IsLit;
        return !(target is Enemy enemy) || enemy.IsOpenToBurst;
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

        mark.icon.enabled = GameSave.Data.bursts < burstsUntilKnown;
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
