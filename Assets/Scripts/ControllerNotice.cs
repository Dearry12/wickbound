using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Memberi tahu saat controller tersambung atau terputus, di layar mana pun, dan mencatatnya di log.
// Membuat dirinya sendiri saat game mulai, jadi tidak perlu dipasang di setiap scene.
public class ControllerNotice : MonoBehaviour
{
    private const float ShowTime = 2.5f;
    private const float FadeTime = 0.25f;

    private Image picture;
    private float timer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        var root = new GameObject("Controller Notice", typeof(Canvas), typeof(CanvasScaler));
        DontDestroyOnLoad(root);
        root.AddComponent<ControllerNotice>();
    }

    private void Awake()
    {
        var canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(640f, 360f);
        scaler.matchWidthOrHeight = 1f;

        picture = new GameObject("Text").AddComponent<Image>();
        picture.raycastTarget = false;
        picture.enabled = false;

        RectTransform place = picture.rectTransform;
        place.SetParent(transform, false);
        place.anchorMin = place.anchorMax = place.pivot = new Vector2(1f, 1f);
        place.anchoredPosition = new Vector2(-12f, -12f);

        foreach (InputDevice device in InputSystem.devices) Log("found", device);
        if (Gamepad.current == null) Debug.Log("[Controller] none found at start");
    }

    private void OnEnable() => InputSystem.onDeviceChange += OnDeviceChange;
    private void OnDisable() => InputSystem.onDeviceChange -= OnDeviceChange;

    private void OnDeviceChange(InputDevice device, InputDeviceChange change)
    {
        bool isAdded = change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected;
        bool isLost = change == InputDeviceChange.Removed || change == InputDeviceChange.Disconnected;
        if (!isAdded && !isLost) return;

        Log(isAdded ? "connected" : "lost", device);
        if (device is Gamepad) Show(GameText.Get(isAdded ? TextId.ControllerOn : TextId.ControllerOff));
    }

    private void Show(string text)
    {
        picture.sprite = PixelText.Get(text, TextLook.Story);
        picture.SetNativeSize();
        picture.rectTransform.sizeDelta = picture.sprite.rect.size;
        timer = ShowTime;
    }

    private void Update()
    {
        timer = Mathf.Max(0f, timer - Time.unscaledDeltaTime);
        picture.enabled = timer > 0f;
        picture.color = new Color(1f, 1f, 1f, Mathf.Clamp01(timer / FadeTime));
    }

    // Satu baris per alat, supaya controller yang tidak terbaca bisa dicari sebabnya dari log.
    private static void Log(string what, InputDevice device)
    {
        var info = device.description;
        Debug.Log($"[Controller] {what}: {device.layout}, \"{info.product}\", {info.manufacturer}, {info.interfaceName}");
    }
}
