using UnityEngine;

// Memunculkan dan menghilangkan sekelompok gambar secara halus. Dipakai petunjuk tombol dan teks ukiran.
[System.Serializable]
public class FadingSprites
{
    [SerializeField] private SpriteRenderer[] parts;
    [SerializeField] private float fadeTime = 0.3f;

    private float alpha;

    public bool IsVisible => alpha > 0f;

    // Dipanggil setiap frame.
    public void Fade(bool visible)
    {
        alpha = Mathf.MoveTowards(alpha, visible ? 1f : 0f, Time.deltaTime / fadeTime);

        foreach (SpriteRenderer part in parts)
        {
            part.enabled = alpha > 0f;
            part.color = new Color(1f, 1f, 1f, alpha);
        }
    }
}
