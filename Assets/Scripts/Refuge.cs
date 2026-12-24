using UnityEngine;

// Tempat aman terakhir yang dilewati. Air dan kegelapan mengembalikan Kindler ke sini tanpa hukuman lain.
public class Refuge : MonoBehaviour
{
    [SerializeField] private KindlerMovement player;
    [SerializeField] private Vector2 size = new Vector2(3f, 2.5f);

    private static Refuge current;

    // Benar kalau pemain sudah melewati salah satu.
    public static bool Exists => current != null;
    public static Vector2 Position => current.transform.position;

    private void Update()
    {
        Vector2 offset = player.transform.position - transform.position;
        bool isHere = Mathf.Abs(offset.x) <= size.x * 0.5f && Mathf.Abs(offset.y) <= size.y * 0.5f;
        if (isHere && player.IsGrounded) current = this;
    }

    private void OnDestroy()
    {
        if (current == this) current = null;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(transform.position, size);
    }
}
