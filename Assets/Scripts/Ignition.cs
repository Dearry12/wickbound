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

    // Ledakan utama: titik tengah, dan true kalau baranya putih panas. Didengarkan oleh efek.
    public event Action<Vector2, bool> Exploded;

    // Ledakan yang menjalar lurus: titik awal, arah, dan panjangnya. Didengarkan oleh efek.
    public event Action<Vector2, float, float> LineExploded;

    // Ledakan susulan. Didengarkan oleh efek dan suara.
    public event Action<Vector2> ChainExploded;

    private KindlerMovement movement;
    private KindlerWick wick;
    private KindlerWeapons weapons;

    private void Awake()
    {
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

        main.TakeHit(damage, direction, tuning.burstKnockback, true);
        if (line > 0f) HitAll(FindInLine(center, direction, line), tuning.splashDamage, direction, main);
        else HitAround(center, tuning.splashDamage, direction, main);

        if (ember.IsSmall) wick.Model.Warm(tuning.smallBurstWick);
        else wick.Model.GainBurst();

        Exploded?.Invoke(center, ember.IsHot);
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
            HitAround(center, tuning.chainDamage, direction, null);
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
            HitAround(center, tuning.chainDamage, center.x >= transform.position.x ? 1f : -1f, null);
            ChainExploded?.Invoke(center);
        }
    }

    private void HitAround(Vector2 center, int damage, float direction, IStrikeTarget except)
    {
        HitAll(Physics2D.OverlapCircleAll(center, tuning.splashRadius, enemyLayer), damage, direction, except);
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
