using UnityEngine;

// Satu tulisan di dunia yang isinya bisa berganti, dan muncul serta hilang dengan halus.
public class WorldText : MonoBehaviour
{
    [SerializeField] private Material material;
    [SerializeField] private TextLook look;
    [SerializeField] private float fadeTime = 0.2f;

    private SpriteRenderer sprite;
    private bool isShown;
    private float alpha;

    private void Awake()
    {
        sprite = gameObject.AddComponent<SpriteRenderer>();
        sprite.sharedMaterial = material;
        sprite.sortingOrder = 31;
        sprite.enabled = false;
    }

    // Teks kosong berarti menghilang.
    public void Show(string text)
    {
        isShown = text != "";
        if (isShown) sprite.sprite = PixelText.Get(text, look);
    }

    private void LateUpdate()
    {
        bool isVisible = isShown && !KindlerInput.IsBlocked;
        alpha = Mathf.MoveTowards(alpha, isVisible ? 1f : 0f, Time.unscaledDeltaTime / fadeTime);
        sprite.enabled = alpha > 0f;
        sprite.color = new Color(1f, 1f, 1f, alpha);
    }
}
