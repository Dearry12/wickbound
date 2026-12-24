using UnityEngine;

// Satu ruangan The Wickwell. Posisi objek ini adalah tengah ruangan.
public class Room : MonoBehaviour
{
    [SerializeField] private Vector2 size = new Vector2(30f, 13f);

    public Vector2 Center => transform.position;
    public Vector2 Size => size;

    // Jatuh sedikit di bawah layar berarti masuk jurang.
    public float FallLimit => Center.y - size.y * 0.5f - 2f;

    public bool Contains(Vector2 point)
    {
        Vector2 offset = point - Center;
        return Mathf.Abs(offset.x) <= size.x * 0.5f && Mathf.Abs(offset.y) <= size.y * 0.5f;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position, size);
    }
}
