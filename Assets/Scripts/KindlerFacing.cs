using UnityEngine;

// Dipasang di KindlerVisual. Membalik gambar sesuai arah hadap.
// Hanya gambar yang dibalik: induk Kindler tetap (1, 1, 1), jadi collider tidak berubah.
public class KindlerFacing : MonoBehaviour
{
    private KindlerMovement movement;

    private void Awake()
    {
        movement = GetComponentInParent<KindlerMovement>();
    }

    // LateUpdate: arah dibaca setelah semua gerakan di frame ini selesai.
    private void LateUpdate()
    {
        transform.localScale = new Vector3(movement.Facing, 1f, 1f);
    }
}
