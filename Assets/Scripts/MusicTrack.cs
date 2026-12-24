using UnityEngine;

// Satu lagu: satu lapisan, atau dua lapisan yang panjangnya sama persis.
[CreateAssetMenu(menuName = "Wickbound/Music Track")]
public class MusicTrack : ScriptableObject
{
    public AudioClip main;
    public AudioClip top;          // boleh kosong
    public bool topReplacesMain;   // benar: berganti (fase boss). Salah: ditambahkan (pertarungan)
    public bool loop = true;
    [Range(0f, 1f)] public float volume = 1f;

    [Header("Detik")]
    public float fadeIn = 1.5f;
    public float topIn = 0.6f;
    public float topOut = 3f;
}
