using UnityEngine;
using UnityEngine.UI;

// Mengisi satu Text di menu atau HUD dari GameText.
[RequireComponent(typeof(Text))]
public class UiText : MonoBehaviour
{
    [SerializeField] private TextId id;

    private void Awake()
    {
        GetComponent<Text>().text = GameText.Get(id);
    }
}
