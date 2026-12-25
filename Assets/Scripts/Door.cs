using UnityEngine;

// Pintu jeruji yang ditarik ke atas. Jalannya langsung terbuka, gerakannya hanya tampilan.
// Bara yang dilempar lolos di sela jerujinya, Kindler tidak.
[RequireComponent(typeof(Collider2D), typeof(SpriteRenderer))]
public class Door : MonoBehaviour
{
    [SerializeField] private Vector2 direction = Vector2.up; // jeruji mendatar bergeser ke samping
    [SerializeField] private float riseHeight = 8f;
    [SerializeField] private float riseTime = 1.2f;
    [SerializeField] private Sound openSound;

    private Vector3 closedPosition;
    private float timer;
    private bool isOpening;

    public bool IsOpen => isOpening;

    // instant: sudah terbuka di permainan sebelumnya.
    public void Open(bool instant)
    {
        if (isOpening) return;

        isOpening = true;
        closedPosition = transform.position;
        timer = instant ? riseTime : 0f;
        GetComponent<Collider2D>().enabled = false;
        if (!instant) AudioManager.Play(openSound);
    }

    private void Update()
    {
        if (!isOpening) return;

        timer += Time.deltaTime;
        float progress = Mathf.Clamp01(timer / riseTime);

        // Mulai berat, lalu makin cepat.
        transform.position = closedPosition + (Vector3)direction * (riseHeight * progress * progress);
        if (progress >= 1f) gameObject.SetActive(false);
    }
}
