using UnityEngine;

// Pintu yang terbuka kalau semua pelitanya menyala bersamaan.
[RequireComponent(typeof(Door))]
public class LampGate : MonoBehaviour
{
    [SerializeField] private EmberLamp[] lamps;

    private void Update()
    {
        foreach (EmberLamp lamp in lamps)
        {
            if (!lamp.IsLit) return;
        }

        foreach (EmberLamp lamp in lamps) lamp.KeepLit();
        GetComponent<Door>().Open(false);
        enabled = false;
    }
}
