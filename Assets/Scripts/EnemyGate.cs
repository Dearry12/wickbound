using UnityEngine;

// Pintu yang terbuka setelah semua musuh di ruangannya kalah, lalu tetap terbuka.
[RequireComponent(typeof(Door))]
public class EnemyGate : MonoBehaviour
{
    [SerializeField] private Enemy[] enemies;

    private void Update()
    {
        foreach (Enemy enemy in enemies)
        {
            if (!enemy.IsDefeated) return;
        }

        GetComponent<Door>().Open(false);
        enabled = false;
    }
}
