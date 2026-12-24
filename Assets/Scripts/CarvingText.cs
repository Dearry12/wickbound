using UnityEngine;

// Tulisan ukiran batu: terbaca selama Kindler berada di dekatnya.
[RequireComponent(typeof(SpriteRenderer))]
public class CarvingText : MonoBehaviour
{
    [SerializeField] private TextId text;
    [SerializeField] private TextLook look = TextLook.Carving;
    [SerializeField] private Transform reader;
    [SerializeField] private float readRange = 2.5f;
    [SerializeField] private float fadeTime = 0.3f;

    // Ukiran di batunya berada di bawah tulisan ini.
    [SerializeField] private Vector2 carvingOffset = new Vector2(0f, -2.25f);

    private SpriteRenderer image;
    private float alpha;

    private void Awake()
    {
        image = GetComponent<SpriteRenderer>();
        image.sprite = PixelText.Get(GameText.Get(text), look);
        image.enabled = false;
    }

    private void Update()
    {
        bool isNear = Vector2.Distance((Vector2)transform.position + carvingOffset, reader.position) <= readRange;
        alpha = Mathf.MoveTowards(alpha, isNear ? 1f : 0f, Time.deltaTime / fadeTime);
        image.enabled = alpha > 0f;
        image.color = new Color(1f, 1f, 1f, alpha);
    }
}
