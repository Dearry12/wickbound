using UnityEngine;

// Dipasang di CameraRig. Mengikuti Kindler dengan halus dan tidak keluar dari ruangan.
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Camera viewCamera;
    [SerializeField] private float followSpeed = 8f;
    [SerializeField] private Vector2 offset = new Vector2(0f, 1.5f);

    // Saat Kindler melesat, kamera menengok ke depan sejauh gerakannya beberapa saat lagi.
    [SerializeField] private TraversalTuning traversal;
    [SerializeField] private float leadSpeed = 5f;

    [Header("Batas ruangan")]
    [SerializeField] private Vector2 roomCenter = new Vector2(10f, 1.5f);
    [SerializeField] private Vector2 roomSize = new Vector2(42f, 14f);

    private KindlerMovement movement;
    private Vector2 lead;

    private void Start()
    {
        if (target != null) movement = target.GetComponent<KindlerMovement>();
        if (target != null) transform.position = Goal();
    }

    // LateUpdate: kamera bergerak setelah Kindler selesai bergerak.
    private void LateUpdate()
    {
        if (target == null) return;

        UpdateLead();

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

    private void UpdateLead()
    {
        if (movement == null || traversal == null) return;

        Vector2 goal = movement.IsFast ? Vector2.ClampMagnitude(movement.Velocity * traversal.cameraLead, traversal.cameraLeadMax) : Vector2.right * (movement.Velocity.x * traversal.cameraRunLead);
        lead = Vector2.Lerp(lead, goal, 1f - Mathf.Exp(-leadSpeed * Time.deltaTime));
    }

    public void Snap()
    {
        lead = Vector2.zero;
        transform.position = Goal();
    }

    private Vector3 Goal()
    {
        float halfHeight = viewCamera.orthographicSize;
        float halfWidth = halfHeight * viewCamera.aspect;

        float x = ClampAxis(target.position.x + offset.x + lead.x, roomCenter.x, roomSize.x, halfWidth);
        float y = ClampAxis(target.position.y + offset.y + lead.y, roomCenter.y, roomSize.y, halfHeight);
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
