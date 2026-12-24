using UnityEngine;

// Tulisan ukiran batu: terbaca selama Kindler berada di dekatnya.
public class CarvingText : MonoBehaviour
{
    [SerializeField] private Transform reader;
    [SerializeField] private float readRange = 2.5f;
    [SerializeField] private FadingSprites text;

    private void Update()
    {
        text.Fade(Vector2.Distance(transform.position, reader.position) <= readRange);
    }
}
