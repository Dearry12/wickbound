using UnityEngine;

// Lapisan latar yang bergeser lebih lambat (atau lebih cepat) daripada area bermain, supaya terasa dalam.
[DefaultExecutionOrder(100)] // setelah CameraFollow
public class Parallax : MonoBehaviour
{
    [SerializeField] private Transform view;

    // 1 bergerak bersama area bermain, 0.2 jauh di belakang, 1.2 di depan layar.
    [SerializeField] private float speed = 0.5f;

    // Sama, untuk naik-turun. 1: diam di tempatnya, seperti area bermain.
    [SerializeField] private float verticalSpeed = 1f;
    [SerializeField] private float anchorY;

    // Saat kamera di sini, lapisan berada tepat di posisi aslinya. Biasanya tengah ruangan.
    [SerializeField] private float anchorX;
    [SerializeField] private float pixelsPerUnit = 32f;

    private float startX;
    private float startY;

    private void Awake()
    {
        startX = transform.position.x;
        startY = transform.position.y;
    }

    private void LateUpdate()
    {
        float x = startX + (view.position.x - anchorX) * (1f - speed);

        float y = startY + (view.position.y - anchorY) * (1f - verticalSpeed);

        // Dibulatkan ke piksel utuh supaya gambar tidak bergetar.
        x = Mathf.Round(x * pixelsPerUnit) / pixelsPerUnit;
        y = Mathf.Round(y * pixelsPerUnit) / pixelsPerUnit;
        transform.position = new Vector3(x, y, transform.position.z);
    }
}
