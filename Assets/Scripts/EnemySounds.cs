using UnityEngine;

// Dipasang di setiap musuh. Aba-aba punya suara sendiri supaya serangan juga bisa didengar.
[RequireComponent(typeof(Enemy))]
public class EnemySounds : MonoBehaviour
{
    [SerializeField] private Sound telegraph;
    [SerializeField] private Sound attack;
    [SerializeField] private Sound slam; // hanya The Snuffer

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
        if (snuffer != null) snuffer.Slammed += OnSlammed;
    }

    private void OnDisable()
    {
        enemy.Telegraphed -= OnTelegraphed;
        enemy.Attacked -= OnAttacked;
        if (snuffer != null) snuffer.Slammed -= OnSlammed;
    }

    private void OnTelegraphed() => AudioManager.Play(telegraph);
    private void OnAttacked() => AudioManager.Play(attack);
    private void OnSlammed() => AudioManager.Play(slam);
}
