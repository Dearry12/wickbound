using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Meledakkan bara: musuh utama, musuh di sekitarnya, lalu bara lain yang cukup dekat.
[RequireComponent(typeof(KindlerMovement), typeof(KindlerWick), typeof(KindlerWeapons))]
public class Ignition : MonoBehaviour
{
    [SerializeField] private CombatTuning tuning;
    [SerializeField] private LayerMask enemyLayer;

    // Pencarian sasaran untuk bara yang dipukul: selebar ini di kiri dan kanan arahnya.
    private const float AimHeight = 4f;

    // Ledakan utama: titik tengah, dan true kalau baranya putih panas. Didengarkan oleh efek.
    public event Action<Vector2, bool> Exploded;

    // Ledakan yang menjalar lurus: titik awal, arah, dan panjangnya. Didengarkan oleh efek.
    public event Action<Vector2, float, float> LineExploded;

    // Ledakan susulan. Didengarkan oleh efek dan suara.
    public event Action<Vector2> ChainExploded;

    // Sebuah bara dipukul dan melesat: titik awalnya. Didengarkan oleh efek dan suara.
    public event Action<Vector2> Shot;

    // Bara yang dipukul meledak di sasarannya, jauh dari tebasan Kindler.
    public event Action<Vector2> ShotExploded;

    private KindlerMovement movement;
    private KindlerWick wick;
    private KindlerWeapons weapons;
    private LayerMask groundLayer;

    public BurstStreak Streak { get; private set; }

    private void Awake()
    {
        groundLayer = LayerMask.GetMask("Ground");
        Streak = gameObject.AddComponent<BurstStreak>();
        Streak.Setup(tuning);
        movement = GetComponent<KindlerMovement>();
        wick = GetComponent<KindlerWick>();
        weapons = GetComponent<KindlerWeapons>();
    }

    // main: musuh yang dipukul. direction: arah Strike, bukan arah dari pusat ledakan,
    // supaya musuh tidak pernah terlempar ke tubuh Kindler.
    public void Explode(Ember ember, IStrikeTarget main, float direction)
    {
        Vector2 center = ember.transform.position;
        float line = weapons.Current.burstLine;
        int damage = ember.IsHot ? tuning.hotBurstDamage : ember.IsSmall ? tuning.smallBurstDamage : tuning.burstDamage;
        ember.Extinguish();

        // Dihitung sebelum melukai, jadi Burst kedua sudah lebih kuat.
        Streak.Add();
        damage += Streak.BonusDamage;
        bool isHot = ember.IsHot || Streak.IsBlazing;

        main.TakeHit(damage, direction, tuning.burstKnockback, true);
        if (line > 0f) HitAll(FindInLine(center, direction, line), tuning.splashDamage, direction, main);
        else HitAround(center, tuning.splashDamage, direction, main, BlastRadius);

        if (ember.IsSmall) wick.Model.Warm(tuning.smallBurstWick);
        else wick.Model.GainBurst();

        Exploded?.Invoke(center, isHot);
        if (line > 0f) LineExploded?.Invoke(center, direction, line);

        if (tuning.airBurstRestoresDash && !movement.IsGrounded) movement.RestoreDash();

        StartCoroutine(Chain(center, direction));
    }

    // Setiap ledakan mencari bara di dekatnya, jadi rantainya bisa merambat.
    private IEnumerator Chain(Vector2 center, float direction)
    {
        var waiting = new List<Ember>();
        Ember.CollectWithin(center, tuning.chainRadius, waiting);

        while (waiting.Count > 0)
        {
            yield return new WaitForSeconds(tuning.chainDelay);

            Ember next = waiting[0];
            waiting.RemoveAt(0);
            if (next == null) continue; // Sudah padam sendiri.

            center = next.transform.position;
            next.Extinguish();
            HitAround(center, tuning.chainDamage, direction, null, tuning.splashRadius);
            wick.Model.Warm(tuning.chainWick);
            ChainExploded?.Invoke(center);

            Ember.CollectWithin(center, tuning.chainRadius, waiting);
        }
    }

    // Untuk Wildfire: semua bara ini meledak berurutan, tanpa menambah Wick.
    public void ExplodeAll(List<Ember> embers)
    {
        StartCoroutine(ExplodeInTurn(embers));
    }

    private IEnumerator ExplodeInTurn(List<Ember> embers)
    {
        foreach (Ember ember in embers)
        {
            yield return new WaitForSeconds(tuning.chainDelay);
            if (ember == null) continue; // Sudah padam sendiri.

            Vector2 center = ember.transform.position;
            ember.Extinguish();
            HitAround(center, tuning.chainDamage, center.x >= transform.position.x ? 1f : -1f, null, tuning.splashRadius);
            ChainExploded?.Invoke(center);
        }
    }

    // Ledakan putih panas dari rangkaian lebih lebar.
    private float BlastRadius => Streak.IsBlazing ? tuning.blazeRadius : tuning.splashRadius;

    private void HitAround(Vector2 center, int damage, float direction, IStrikeTarget except, float radius)
    {
        HitAll(Physics2D.OverlapCircleAll(center, radius, enemyLayer), damage, direction, except);
    }

    // Apakah Burst ada gunanya di sini? Dipakai tanda, Ember Shot, dan bidikannya, supaya aturannya sama.
    public static bool CanBurst(Collider2D hit)
    {
        if (!hit.TryGetComponent(out IStrikeTarget target) || target is CinderBlob) return false;
        if (target is Lamp lamp) return !lamp.IsLit;
        if (target is EmberLamp emberLamp) return !emberLamp.IsLit;
        return !(target is Enemy enemy) || enemy.IsOpenToBurst;
    }

    // Memukul baranya sendiri. Ia melesat ke arah tebasan, sedikit dibantu ke sasaran di depannya.
    public void Shoot(Ember ember, bool isUpward)
    {
        Vector2 start = ember.transform.position;
        Vector2 aim = isUpward ? Vector2.up : Vector2.right * movement.Facing;
        var shot = ember.gameObject.AddComponent<EmberShot>();
        shot.Begin(this, tuning, FindAim(start, aim), movement.Facing, enemyLayer, groundLayer);
        Shot?.Invoke(start);
    }

    // Dipanggil EmberShot saat menyentuh sasaran.
    public void ExplodeShot(Ember ember, IStrikeTarget target, float direction)
    {
        Vector2 center = ember.transform.position;
        Explode(ember, target, direction);
        if (CombatFeel.Instance != null) CombatFeel.Instance.PlayBurst();
        ShotExploded?.Invoke(center);
    }

    private Vector2 FindAim(Vector2 start, Vector2 aim)
    {
        float length = tuning.shotDistance;
        Vector2 size = aim.x != 0f ? new Vector2(length, AimHeight) : new Vector2(AimHeight, length);
        Vector2 best = aim;
        float nearest = float.PositiveInfinity;

        foreach (Collider2D hit in Physics2D.OverlapBoxAll(start + aim * (length * 0.5f), size, 0f, enemyLayer))
        {
            Vector2 toTarget = (Vector2)hit.bounds.center - start;
            if (toTarget.magnitude >= nearest || !CanBurst(hit) || IsBehindWall(start, toTarget)) continue;

            // Yang tinggi tetap dituju lurus selama bara sudah setinggi badannya.
            bool isLevel = aim.x != 0f && start.y > hit.bounds.min.y && start.y < hit.bounds.max.y;
            best = isLevel ? aim : toTarget.normalized;
            nearest = toTarget.magnitude;
        }

        return best;
    }

    private bool IsBehindWall(Vector2 start, Vector2 toTarget)
    {
        foreach (RaycastHit2D wall in Physics2D.RaycastAll(start, toTarget.normalized, toTarget.magnitude, groundLayer))
        {
            if (!wall.collider.usedByEffector && !wall.collider.TryGetComponent(out Door _)) return true;
        }

        return false;
    }

    private Collider2D[] FindInLine(Vector2 center, float direction, float length)
    {
        Vector2 middle = center + Vector2.right * (direction * length * 0.5f);
        return Physics2D.OverlapBoxAll(middle, new Vector2(length, tuning.lineHeight), 0f, enemyLayer);
    }

    // Dipakai Strike: musuh yang akan kena ledakannya tidak dipukul dua kali.
    public bool IsInBlast(Collider2D hit, Vector2 center, float direction)
    {
        float line = weapons.Current.burstLine;
        if (line > 0f) return Array.IndexOf(FindInLine(center, direction, line), hit) >= 0;
        return Vector2.Distance(hit.ClosestPoint(center), center) <= tuning.splashRadius;
    }

    private void HitAll(Collider2D[] hits, int damage, float direction, IStrikeTarget except)
    {
        foreach (Collider2D hit in hits)
        {
            if (!hit.TryGetComponent(out IStrikeTarget target) || target == except) continue;
            target.TakeHit(damage, direction, tuning.burstKnockback, true);
        }
    }
}
