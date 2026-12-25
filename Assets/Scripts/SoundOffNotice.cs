using UnityEngine;

// Memberi tahu bahwa efek suara sedang 0. Tanpa ini, game yang bisu terlihat seperti game yang rusak.
public class SoundOffNotice : MonoBehaviour
{
    [SerializeField] private GameObject content;

    private void OnEnable() => Show();
    private void Update() => Show();

    private void Show()
    {
        content.SetActive(GameSave.Data.volume <= 0f);
    }
}
