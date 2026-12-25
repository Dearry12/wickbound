using System;
using System.Collections.Generic;
using UnityEngine;

// Bara yang sedang melayang. Menempel di lantai atau di musuh, lalu menjadi bara biasa.
public class ThrownEmber : MonoBehaviour
{
    private const float Radius = 0.15f;
    private const float EnemyReach = 0.25f;
    private const float MaxTime = 2f; // jatuh ke jurang: hilang

    // Bara Dash lahir setinggi badan Kindler. Bara lempar juga, supaya aturan ledaknya sama.
    private const float BodyHeight = 0.7f;

    private static readonly List<ThrownEmber> active = new List<ThrownEmber>();

    // Dibaca pelita dan air.
    public static IReadOnlyList<ThrownEmber> Active => active;

    private CombatTuning tuning;
    private Ember emberPrefab;
    private LayerMask enemyLayer;
    private LayerMask groundLayer;
    private Action landed;

    private Vector2 position;
    private Vector2 velocity;
    private float startX;
    private float time;
    private EffectSprite effect;

    public void Begin(Vector2 start, float facing, CombatTuning newTuning, Ember prefab, LayerMask enemies, LayerMask ground, Action onLanded)
    {
        tuning = newTuning;
        emberPrefab = prefab;
        enemyLayer = enemies;
        groundLayer = ground;
        landed = onLanded;

        position = start;
        startX = start.x;
        velocity = new Vector2(facing * tuning.throwSpeed, tuning.throwLift);
        transform.position = position;
        effect = EffectPlayer.Play("ember_throw", position, facing, transform);
    }

    private void OnEnable() => active.Add(this);
    private void OnDisable() => active.Remove(this);

    // Jatuh ke air.
    public void PutOut() => Finish();

    private void FixedUpdate()
    {
        time += Time.fixedDeltaTime;
        if (time > MaxTime)
        {
            Finish();
            return;
        }

        if (StickToEnemy()) return;

        velocity.y -= tuning.throwGravity * Time.fixedDeltaTime;

        // Dilempar dari tempat tinggi pun tidak lebih jauh: sisanya jatuh lurus.
        if (Mathf.Abs(position.x - startX) >= tuning.throwDistance) velocity.x = 0f;

        if (TouchGround()) return;

        position += velocity * Time.fixedDeltaTime;
        transform.position = position;
    }

    private bool StickToEnemy()
    {
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(position, EnemyReach, enemyLayer))
        {
            // Pelita arena hanya trigger: bara melewatinya dan tetap sampai ke musuh.
            if (hit.isTrigger || !hit.TryGetComponent(out IStrikeTarget _)) continue;

            Ember ember = Instantiate(emberPrefab, position, Quaternion.identity);
            ember.BurnFor(tuning.thrownLifetime);
            if (hit.TryGetComponent(out Enemy enemy)) ember.StickTo(enemy);
            Land();
            return true;
        }

        return false;
    }

    private bool TouchGround()
    {
        Vector2 step = velocity * Time.fixedDeltaTime;

        foreach (RaycastHit2D hit in Physics2D.CircleCastAll(position, Radius, step.normalized, step.magnitude, groundLayer))
        {
            if (hit.collider.TryGetComponent(out Door _)) continue; // lolos di sela jeruji

            // Dilihat dari permukaan yang disentuh, bukan dari tinggi collider-nya:
            // lantai satu ruangan bisa berupa satu collider besar yang bertingkat.
            bool isAbove = hit.distance > 0f && hit.normal.y > 0.5f;

            if (isAbove && velocity.y < 0f)
            {
                Vector2 floor = hit.point;
                Ember ember = Instantiate(emberPrefab, floor + Vector2.up * BodyHeight, Quaternion.identity);
                ember.BurnFor(tuning.thrownLifetime);
                EffectPlayer.Play("ember_land", floor);
                Land();
                return true;
            }

            // Pijakan satu arah ditembus dari bawah. Dinding dan langit-langit menghentikan lemparannya.
            if (isAbove || hit.collider.usedByEffector) continue;
            if (Mathf.Abs(hit.normal.x) > Mathf.Abs(hit.normal.y)) velocity.x = 0f;
            else velocity.y = Mathf.Min(velocity.y, 0f);
        }

        return false;
    }

    private void Land()
    {
        landed?.Invoke();
        Finish();
    }

    private void Finish()
    {
        if (effect != null) effect.Stop();
        Destroy(gameObject);
        enabled = false;
    }
}
