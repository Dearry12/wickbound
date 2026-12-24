using UnityEngine;
using UnityEngine.UI;

// Gambar tombol di HUD. Berganti sendiri menurut alat yang terakhir dipakai pemain.
[RequireComponent(typeof(Image))]
public class HudKey : MonoBehaviour
{
    [SerializeField] private GameAction action;

    private Image image;

    private void Awake()
    {
        image = GetComponent<Image>();
        Show();
    }

    private void Update() => Show();

    public void SetAction(GameAction newAction)
    {
        action = newAction;
        if (image != null) Show();
    }

    private void Show()
    {
        Sprite sprite = ButtonIcons.Get(action, KindlerInput.Device);
        if (image.sprite == sprite) return;

        image.sprite = sprite;
        image.rectTransform.sizeDelta = sprite.rect.size;
    }
}
