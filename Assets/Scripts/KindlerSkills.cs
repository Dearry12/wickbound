using System;
using System.Collections.Generic;
using UnityEngine;

public enum Skill { EmberThrow, Wildfire }

// Kemampuan yang didapat dari Rest Brazier. Keduanya dibayar dengan Wick.
[RequireComponent(typeof(KindlerMovement), typeof(KindlerWick), typeof(KindlerHealth))]
public class KindlerSkills : MonoBehaviour
{
    [SerializeField] private CombatTuning tuning;
    [SerializeField] private Ember emberPrefab;
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private LayerMask groundLayer;

    // Lantai dicari sejauh ini di bawah Kindler, kalau Wildfire dilepas di udara.
    private const float GroundReach = 12f;

    // Didengarkan oleh efek, suara, animasi, HUD, dan petunjuk.
    public event Action<Skill> Used;
    public event Action<Skill> Failed;        // sudah punya, tetapi Wick kurang
    public event Action EmberLanded;
    public event Action<Vector2> WildfireLit; // titik di lantai

    private readonly HashSet<Skill> unlocked = new HashSet<Skill>();
    private KindlerMovement movement;
    private KindlerWick wick;
    private KindlerHealth health;
    private Ignition ignition;
    private Collider2D box;
    private float nextThrowTime;

    private void Awake()
    {
        movement = GetComponent<KindlerMovement>();
        wick = GetComponent<KindlerWick>();
        health = GetComponent<KindlerHealth>();
        ignition = GetComponent<Ignition>();
        box = GetComponent<Collider2D>();
    }

    public void Unlock(Skill skill) => unlocked.Add(skill);

    public bool Has(Skill skill) => unlocked.Contains(skill);

    // Untuk HUD: Wick cukup dan jeda lemparan sudah lewat.
    public bool IsReady(Skill skill)
    {
        return HasEnoughWick(skill) && (skill != Skill.EmberThrow || Time.time >= nextThrowTime);
    }

    private bool HasEnoughWick(Skill skill)
    {
        return wick.Model.Value >= (skill == Skill.EmberThrow ? tuning.throwCost : tuning.wildfireMinWick);
    }

    private void Update()
    {
        if (health.IsDying || movement.IsDashing || movement.IsPlunging || movement.IsTaken) return;

        if (KindlerInput.ThrowPressed && Time.time >= nextThrowTime && CanUse(Skill.EmberThrow)) ThrowEmber();
        if (KindlerInput.WildfirePressed && CanUse(Skill.Wildfire)) LightWildfire();
    }

    private bool CanUse(Skill skill)
    {
        if (!Has(skill)) return false;
        if (HasEnoughWick(skill)) return true;

        Failed?.Invoke(skill);
        return false;
    }

    private void ThrowEmber()
    {
        nextThrowTime = Time.time + tuning.throwCooldown;
        wick.Model.Spend(tuning.throwCost);

        var thrown = new GameObject("Ember Throw").AddComponent<ThrownEmber>();
        thrown.Begin(transform.position, movement.Facing, tuning, emberPrefab, enemyLayer, groundLayer, () => EmberLanded?.Invoke());
        Used?.Invoke(Skill.EmberThrow);
    }

    // Seluruh Wick terbakar sekaligus. Ledakannya tidak mengembalikan Wick.
    private void LightWildfire()
    {
        wick.Model.Spend(wick.Model.Value);

        var feet = new Vector2(box.bounds.center.x, box.bounds.min.y);
        RaycastHit2D ground = Physics2D.Raycast(transform.position, Vector2.down, GroundReach, groundLayer);
        Vector2 floor = ground ? ground.point : feet;

        BurnFloor(floor);
        ignition.ExplodeAll(Ember.CollectVisible(Camera.main));

        if (CombatFeel.Instance != null) CombatFeel.Instance.PlayBurst();
        WildfireLit?.Invoke(floor);
        Used?.Invoke(Skill.Wildfire);
    }

    // Api menjalar di lantai yang sama. Musuh yang terbang tinggi tidak kena.
    private void BurnFloor(Vector2 floor)
    {
        var center = floor + Vector2.up * (tuning.wildfireHeight * 0.5f);
        var size = new Vector2(tuning.wildfireReach * 2f, tuning.wildfireHeight);

        foreach (Collider2D hit in Physics2D.OverlapBoxAll(center, size, 0f, enemyLayer))
        {
            if (!hit.TryGetComponent(out IStrikeTarget target)) continue;

            float direction = hit.bounds.center.x >= floor.x ? 1f : -1f;
            target.TakeHit(tuning.wildfireDamage, direction, tuning.wildfireKnockback, true);
        }
    }
}
