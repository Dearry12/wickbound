using UnityEngine;

// Satu bentuk latar yang bergerak lurus lalu mengulang: tetesan lilin, abu, bayangan yang melintas.
public class BackdropDrift : MonoBehaviour
{
    [SerializeField] private Vector2 travel = new Vector2(0f, -8f);
    [SerializeField] private float moveTime = 2f;
    [SerializeField] private float restTime = 1f;  // tidak terlihat selama ini
    [SerializeField] private float offset;         // detik
    [SerializeField] private bool speedsUp;        // seperti benda jatuh
    [SerializeField] private float bob;            // naik-turun kecil di sepanjang jalan
    [SerializeField] private Sprite[] frames;      // boleh kosong
    [SerializeField] private float frameTime = 0.15f;
    [SerializeField] private SpriteRenderer splash; // boleh kosong: muncul sebentar di ujungnya

    private const float SplashTime = 0.25f;
    private const float PixelsPerUnit = 32f;

    private SpriteRenderer sprite;
    private Vector3 start;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        start = transform.localPosition;
        if (splash != null) splash.transform.SetParent(transform.parent, true);
    }

    private void Update()
    {
        float time = Mathf.Repeat(Time.time + offset, moveTime + restTime);
        bool isMoving = time < moveTime;
        sprite.enabled = isMoving;
        if (splash != null) splash.enabled = !isMoving && time - moveTime < SplashTime;
        if (!isMoving) return;

        float part = time / moveTime;
        if (speedsUp) part *= part;
        Vector3 place = start + (Vector3)(travel * part) + Vector3.up * (Mathf.Sin(time * 4f) * bob);
        transform.localPosition = new Vector3(Mathf.Round(place.x * PixelsPerUnit) / PixelsPerUnit, Mathf.Round(place.y * PixelsPerUnit) / PixelsPerUnit, place.z);
        if (frames.Length > 0) sprite.sprite = frames[(int)(time / frameTime) % frames.Length];
    }
}
