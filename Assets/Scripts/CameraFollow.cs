using UnityEngine;

// Dipasang di CameraRig. Mengikuti Kindler dengan halus dan tidak keluar dari ruangan.
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Camera viewCamera;
    [SerializeField] private float followSpeed = 8f;
    [SerializeField] private Vector2 offset = new Vector2(0f, 1.5f);

    [Header("Batas ruangan")]
    [SerializeField] private Vector2 roomCenter = new Vector2(10f, 1.5f);
    [SerializeField] private Vector2 roomSize = new Vector2(42f, 14f);

    private void Start()
    {
        if (target != null) transform.position = Goal();
    }

    // LateUpdate: kamera bergerak setelah Kindler selesai bergerak.
    private void LateUpdate()
    {
        if (target == null) return;

        // Rumus ini memberi kehalusan yang sama di 60 maupun 120 frame per detik.
        float blend = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, Goal(), blend);
    }

    // Dipanggil RoomTracker setiap Kindler masuk ke ruangan lain.
    public void SetRoom(Vector2 center, Vector2 size)
    {
        roomCenter = center;
        roomSize = size;
    }

    public void Snap()
    {
        transform.position = Goal();
    }

    private Vector3 Goal()
    {
        float halfHeight = viewCamera.orthographicSize;
        float halfWidth = halfHeight * viewCamera.aspect;

        float x = ClampAxis(target.position.x + offset.x, roomCenter.x, roomSize.x, halfWidth);
        float y = ClampAxis(target.position.y + offset.y, roomCenter.y, roomSize.y, halfHeight);
        return new Vector3(x, y, 0f);
    }

    private static float ClampAxis(float value, float center, float size, float halfView)
    {
        float room = size * 0.5f - halfView;

        // Ruangan lebih kecil dari layar: kamera diam di tengah.
        return room <= 0f ? center : Mathf.Clamp(value, center - room, center + room);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(roomCenter, roomSize);
    }
}
