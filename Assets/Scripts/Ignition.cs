using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Meledakkan bara: musuh utama, musuh di sekitarnya, lalu bara lain yang cukup dekat.
[RequireComponent(typeof(KindlerMovement), typeof(KindlerWick))]
public class Ignition : MonoBehaviour
{
    [SerializeField] private CombatTuning tuning;
    [SerializeField] private LayerMask enemyLayer;

    // Ledakan utama: titik tengah, dan true kalau baranya putih panas. Didengarkan oleh efek.
    public event Action<Vector2, bool> Exploded;

    // Ledakan susulan. Didengarkan oleh efek dan suara.
    public event Action<Vector2> ChainExploded;

    private KindlerMovement movement;
    private KindlerWick wick;

    private void Awake()
    {
        movement = GetComponent<KindlerMovement>();
        wick = GetComponent<KindlerWick>();
    }

    // main: musuh yang dipukul. direction: arah Strike, bukan arah dari pusat ledakan,
    // supaya musuh tidak pernah terlempar ke tubuh Kindler.
    public void Explode(Ember ember, IStrikeTarget main, float direction)
    {
        Vector2 center = ember.transform.position;
        int damage = ember.IsHot ? tuning.hotBurstDamage : tuning.burstDamage;
        ember.Extinguish();

        main.TakeHit(damage, direction, tuning.burstKnockback, true);
        HitAround(center, tuning.splashDamage, direction, main);
        wick.Model.GainBurst();
        Exploded?.Invoke(center, ember.IsHot);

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
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(center, tuning.splashRadius, enemyLayer))
        {
            if (!hit.TryGetComponent(out IStrikeTarget target) || target == except) continue;
            target.TakeHit(damage, direction, tuning.burstKnockback, true);
        }
    }
}
