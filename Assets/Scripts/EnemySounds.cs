using UnityEngine;

// Dipasang di setiap musuh. Aba-aba punya suara sendiri supaya serangan juga bisa didengar.
[RequireComponent(typeof(Enemy))]
public class EnemySounds : MonoBehaviour
{
    [SerializeField] private Sound telegraph;
    [SerializeField] private Sound attack;
    [SerializeField] private Sound slam; // hanya The Snuffer

    [Header("Bahan tubuhnya, menumpang di atas suara pukulan Kindler")]
    [SerializeField] private Sound hit;
    [SerializeField] private Sound defeat;
    [SerializeField] private Sound deflect; // pukulan tidak mempan
    [SerializeField] private Sound armorBroken; // hanya Crusted Ashling

    private Enemy enemy;
    private Snuffer snuffer; // null untuk musuh biasa

    private void Awake()
    {
        enemy = GetComponent<Enemy>();
        snuffer = enemy as Snuffer;
    }

    private void OnEnable()
    {
        enemy.Telegraphed += OnTelegraphed;
        enemy.Attacked += OnAttacked;
        enemy.Damaged += OnDamaged;
        enemy.Defeated += OnDefeated;
        enemy.Deflected += OnDeflected;
        enemy.ArmorBroken += OnArmorBroken;
        if (snuffer != null) snuffer.Slammed += OnSlammed;
    }

    private void OnDisable()
    {
        enemy.Telegraphed -= OnTelegraphed;
        enemy.Attacked -= OnAttacked;
        enemy.Damaged -= OnDamaged;
        enemy.Defeated -= OnDefeated;
        enemy.Deflected -= OnDeflected;
        enemy.ArmorBroken -= OnArmorBroken;
        if (snuffer != null) snuffer.Slammed -= OnSlammed;
    }

    private void OnTelegraphed() => AudioManager.Play(telegraph);
    private void OnAttacked() => AudioManager.Play(attack);
    private void OnDamaged() => AudioManager.Play(hit);
    private void OnDefeated() => AudioManager.Play(defeat);
    private void OnDeflected() => AudioManager.Play(deflect);
    private void OnArmorBroken() => AudioManager.Play(armorBroken);
    private void OnSlammed() => AudioManager.Play(slam);
}
