using UnityEngine;

// Lapisan latar yang bergeser lebih lambat (atau lebih cepat) daripada area bermain, supaya terasa dalam.
[DefaultExecutionOrder(100)] // setelah CameraFollow
public class Parallax : MonoBehaviour
{
    [SerializeField] private Transform view;

    // 1 bergerak bersama area bermain, 0.2 jauh di belakang, 1.2 di depan layar.
    [SerializeField] private float speed = 0.5f;

    // Saat kamera di sini, lapisan berada tepat di posisi aslinya. Biasanya tengah ruangan.
    [SerializeField] private float anchorX;
    [SerializeField] private float pixelsPerUnit = 32f;

    private float startX;

    private void Awake()
    {
        startX = transform.position.x;
    }

    private void LateUpdate()
    {
        float x = startX + (view.position.x - anchorX) * (1f - speed);

        // Dibulatkan ke piksel utuh supaya gambar tidak bergetar.
        x = Mathf.Round(x * pixelsPerUnit) / pixelsPerUnit;
        transform.position = new Vector3(x, transform.position.y, transform.position.z);
    }
}
