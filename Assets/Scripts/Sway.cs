using UnityEngine;

// Benda gantung di latar yang berayun pelan dari titik tumpunya.
public class Sway : MonoBehaviour
{
    [SerializeField] private float angle = 4f;
    [SerializeField] private float period = 5f;
    [SerializeField] private float offset; // supaya tidak berayun bersamaan

    private void Update()
    {
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin((Time.time / period + offset) * Mathf.PI * 2f) * angle);
    }
}
