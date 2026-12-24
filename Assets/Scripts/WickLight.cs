using UnityEngine;
using UnityEngine.Rendering.Universal;

// Menerjemahkan Wick menjadi cahaya. Hanya membaca, tidak pernah mengubah Wick.
[RequireComponent(typeof(Light2D))]
public class WickLight : MonoBehaviour
{
    [SerializeField] private KindlerWick target;

    [Header("Luas cahaya")]
    [SerializeField] private float emptyRadius = 2f;
    [SerializeField] private float fullRadius = 7f;
    [SerializeField] private float smoothTime = 0.1f;

    [Header("Kilatan Burst")]
    [SerializeField] private float flashRadius = 9f;
    [SerializeField] private float flashDuration = 0.4f;

    [Header("Warna")]
    [SerializeField] private Color normalColor = new Color(1f, 0.85f, 0.60f);
    [SerializeField] private Color fadingColor = new Color(0.80f, 0.35f, 0.18f);

    private Light2D wickLight;
    private float radius;
    private float radiusVelocity;
    private float flashTimer;

    private void Awake()
    {
        wickLight = GetComponent<Light2D>();
        radius = fullRadius;
    }

    public void Flash()
    {
        if (!GameSave.Data.reduceFlashes) flashTimer = flashDuration;
    }

    // LateUpdate berjalan setelah semua Update, jadi cahaya mengikuti posisi terbaru Kindler.
    private void LateUpdate()
    {
        if (target == null) return;

        transform.position = target.transform.position;

        float goal = Mathf.Lerp(emptyRadius, fullRadius, target.Model.Normalized);
        // Saat hit stop deltaTime bernilai 0, dan SmoothDamp bisa membagi dengan 0.
        if (Time.deltaTime > 0f) radius = Mathf.SmoothDamp(radius, goal, ref radiusVelocity, smoothTime);

        // Kilatan dimulai lebar, lalu mengecil kembali ke radius Wick yang baru.
        flashTimer = Mathf.Max(0f, flashTimer - Time.deltaTime);
        float shown = Mathf.Lerp(radius, Mathf.Max(radius, flashRadius), flashTimer / flashDuration);

        wickLight.pointLightOuterRadius = shown;
        wickLight.pointLightInnerRadius = shown * 0.35f;
        wickLight.color = target.Model.State == WickState.Fading ? fadingColor : normalColor;
    }
}