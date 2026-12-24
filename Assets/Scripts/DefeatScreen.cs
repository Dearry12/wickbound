using UnityEngine;
using UnityEngine.UI;

// Layar kalah: dunia menggelap, dan satu lilin yang meleleh terbentuk lagi. Tidak menahan pemain.
public class DefeatScreen : MonoBehaviour
{
    [SerializeField] private KindlerHealth player;
    [SerializeField] private CanvasGroup content;
    [SerializeField] private RectTransform candle;
    [SerializeField] private Image flame;
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float stayTime = 0.9f; // setelah Kindler terbentuk lagi
    [SerializeField] private float fadeTime = 0.2f;
    [SerializeField] private Vector2 candleHeight = new Vector2(6f, 44f);

    private const float FrameTime = 0.09f;

    private float timer;
    private float growth;

    private void OnEnable()
    {
        content.alpha = 0f;
        content.gameObject.SetActive(false);
        player.Died += OnDied;
    }

    private void OnDisable() => player.Died -= OnDied;

    private void OnDied()
    {
        timer = stayTime;
        growth = 0f;
        content.gameObject.SetActive(true);
    }

    private void Update()
    {
        if (!content.gameObject.activeSelf) return;

        if (!player.IsDying) timer -= Time.deltaTime;
        content.alpha = Mathf.MoveTowards(content.alpha, timer > 0f ? 1f : 0f, Time.deltaTime / fadeTime);
        if (timer <= 0f && content.alpha <= 0f) content.gameObject.SetActive(false);

        growth = Mathf.MoveTowards(growth, player.IsDying ? 0f : 1f, Time.deltaTime / (stayTime * 0.6f));
        float height = Mathf.Round(Mathf.Lerp(candleHeight.x, candleHeight.y, growth));
        candle.sizeDelta = new Vector2(candle.sizeDelta.x, height);
        flame.enabled = growth >= 1f;
        flame.rectTransform.anchoredPosition = new Vector2(0f, height + 3f);
        flame.sprite = frames[(int)(Time.time / FrameTime) % frames.Length];
    }
}
