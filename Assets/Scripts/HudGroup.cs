using UnityEngine;

// Semua unsur HUD saat bermain. Memudar selama kendali diambil menu atau adegan, supaya tidak bertumpuk.
[RequireComponent(typeof(CanvasGroup))]
public class HudGroup : MonoBehaviour
{
    [SerializeField] private float fadeTime = 0.15f;

    private CanvasGroup group;

    private void Awake() => group = GetComponent<CanvasGroup>();

    private void Update()
    {
        group.alpha = Mathf.MoveTowards(group.alpha, KindlerInput.IsBlocked ? 0f : 1f, Time.unscaledDeltaTime / fadeTime);
    }
}
