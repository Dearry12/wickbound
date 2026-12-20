using UnityEngine;
using UnityEngine.Rendering.Universal;

// Dipasang di Beacon. Selama menyala, cahayanya memulihkan Wick milik Kindler.
[RequireComponent(typeof(Light2D))]
public class WarmLight : MonoBehaviour
{
    [SerializeField] private KindlerWick target;
    [SerializeField] private float recoverPerSecond = 20f;

    // Bagian tepi cahaya terlalu redup untuk terasa hangat.
    [SerializeField] private float reach = 0.7f;

    private Light2D source;

    private void Awake()
    {
        source = GetComponent<Light2D>();
    }

    private void Update()
    {
        if (target == null || source.intensity <= 0f) return;

        float distance = Vector2.Distance(transform.position, target.transform.position);
        if (distance > source.pointLightOuterRadius * reach) return;

        target.Model.Warm(recoverPerSecond * Time.deltaTime);
    }
}
