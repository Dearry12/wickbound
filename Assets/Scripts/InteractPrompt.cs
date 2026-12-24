using UnityEngine;

// Petunjuk tombol di atas Rest Brazier.
[RequireComponent(typeof(HintLine))]
public class InteractPrompt : MonoBehaviour
{
    private HintLine line;

    private void Awake()
    {
        line = GetComponent<HintLine>();
    }

    public void Show(bool visible)
    {
        line.SetAlpha(visible ? 1f : 0f);
    }
}
