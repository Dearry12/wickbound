using UnityEngine;

// Tujuan permainan sebagai gambar: menara dari samping, dengan api kecil setinggi Kindler sekarang.
public class TowerMap : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private RectTransform marker;
    [SerializeField] private float lowest = 0f;   // tinggi lantai pertama, dalam unit
    [SerializeField] private float highest = 100f; // tinggi Spire
    [SerializeField] private float bottom = 6f;   // letaknya di gambar
    [SerializeField] private float top = 96f;

    private void Update()
    {
        float climbed = Mathf.InverseLerp(lowest, highest, player.position.y);
        marker.anchoredPosition = new Vector2(marker.anchoredPosition.x, Mathf.Round(Mathf.Lerp(bottom, top, climbed)));
    }
}
