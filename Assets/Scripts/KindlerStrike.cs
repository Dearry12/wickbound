using UnityEngine;
using UnityEngine.InputSystem;

// Serangan Kindler. Strike di dekat bara berubah menjadi Ignition Burst.
[RequireComponent(typeof(KindlerMovement))]
public class KindlerStrike : MonoBehaviour
{
    [Header("Strike")]
    [SerializeField] private Vector2 hitboxSize = new Vector2(1.4f, 1.2f);
    [SerializeField] private float hitboxOffset = 1f;
    [SerializeField] private float cooldown = 0.26f;
    [SerializeField] private int strikeDamage = 1;
    [SerializeField] private float strikeKnockback = 0.4f;
    [SerializeField] private LayerMask enemyLayer;

    [Header("Ignition Burst")]
    [SerializeField] private float igniteRadius = 1.5f;
    [SerializeField] private int burstDamage = 4;
    [SerializeField] private float burstKnockback = 3f;

    private KindlerMovement movement;
    private float nextStrikeTime;

    private void Awake()
    {
        movement = GetComponent<KindlerMovement>();
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.jKey.wasPressedThisFrame) return;
        if (movement.IsDashing || Time.time < nextStrikeTime) return;

        nextStrikeTime = Time.time + cooldown;
        Strike();
    }

    private void Strike()
    {
        Collider2D[] hits = Physics2D.OverlapBoxAll(HitboxCenter(movement.Facing), hitboxSize, 0f, enemyLayer);

        foreach (Collider2D hit in hits)
        {
            if (!hit.TryGetComponent(out TrainingDummy target)) continue;

            Ember ember = Ember.FindNearest(hit.transform.position, igniteRadius);

            if (ember != null)
            {
                ember.Extinguish();
                target.TakeHit(burstDamage, movement.Facing, burstKnockback, true);
            }
            else
            {
                target.TakeHit(strikeDamage, movement.Facing, strikeKnockback, false);
            }
        }
    }

    private Vector2 HitboxCenter(float facing)
    {
        return (Vector2)transform.position + Vector2.right * (facing * hitboxOffset);
    }

    // Kotak merah di Scene view, hanya untuk membantu tuning.
    private void OnDrawGizmosSelected()
    {
        float facing = movement != null ? movement.Facing : 1f;
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(HitboxCenter(facing), hitboxSize);
    }
}