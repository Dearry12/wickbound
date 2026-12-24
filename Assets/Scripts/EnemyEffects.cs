using UnityEngine;

// Debu, serbuk, dan pecahan milik musuh. Hanya mendengarkan dan membaca Enemy, tidak mengubah serangannya.
// Semua nama efek boleh kosong. Pusat efeknya adalah tengah badan musuh, atau tengah tudung untuk The Snuffer.
public class EnemyEffects : MonoBehaviour
{
    [SerializeField] private Enemy enemy;
    [SerializeField] private Transform origin;

    [Header("Nama efek di EffectPlayer")]
    [SerializeField] private string attack; // saat serangan dimulai
    [SerializeField] private string trail;  // tertinggal selama menyerang
    [SerializeField] private string land;   // saat serangan selesai
    [SerializeField] private string defeat;

    [SerializeField] private bool attackFollows; // efek serangannya menempel di pusatnya
    [SerializeField] private float trailGap = 0.05f;

    private bool wasAttacking;
    private float trailTimer;

    private void OnEnable()
    {
        enemy.Attacked += OnAttacked;
        enemy.Defeated += OnDefeated;
    }

    private void OnDisable()
    {
        enemy.Attacked -= OnAttacked;
        enemy.Defeated -= OnDefeated;
    }

    private void Update()
    {
        bool isAttacking = enemy.IsAttacking && !enemy.IsDefeated;

        if (isAttacking)
        {
            trailTimer -= Time.deltaTime;
            if (trailTimer <= 0f)
            {
                trailTimer = trailGap;
                Play(trail);
            }
        }
        else if (wasAttacking && !enemy.IsDefeated)
        {
            Play(land);
        }

        wasAttacking = isAttacking;
    }

    private void OnAttacked()
    {
        trailTimer = 0f;
        if (attack != "") EffectPlayer.Play(attack, origin.position, enemy.Facing, attackFollows ? origin : null);
    }

    private void OnDefeated()
    {
        Play(defeat);
    }

    private void Play(string effect)
    {
        if (effect != "") EffectPlayer.Play(effect, origin.position, enemy.Facing);
    }
}
