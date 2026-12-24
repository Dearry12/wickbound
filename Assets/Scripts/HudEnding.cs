using UnityEngine;
using UnityEngine.UI;

// Kalimat penutup setelah tungku menyala dan cahaya memenuhi The Wickwell.
[RequireComponent(typeof(Text))]
public class HudEnding : MonoBehaviour
{
    [SerializeField] private Furnace furnace;
    [SerializeField] private float fadeTime = 1f;

    private Text text;
    private float shown;

    private void Awake()
    {
        text = GetComponent<Text>();
        text.canvasRenderer.SetAlpha(0f);
    }

    private void Update()
    {
        if (!furnace.IsWorldLit) return;

        shown = Mathf.MoveTowards(shown, 1f, Time.deltaTime / fadeTime);
        text.canvasRenderer.SetAlpha(shown);
    }
}
