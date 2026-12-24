using System;
using System.Collections.Generic;
using UnityEngine;

// Satu gerakan musuh: deretan gambar dan cara memutarnya.
[Serializable]
public class EnemyClip
{
    public string name;
    public Sprite[] frames;

    // Lama satu putaran atau satu kali main, dalam detik.
    public float seconds;
    public bool loop;

    // Kalau diisi, putarannya mengikuti jarak tempuh (unit per putaran), jadi kaki tidak bergeser.
    public float stride;

    // Letak tangan di setiap gambar, diukur dari titik pijak.
    public Vector2[] hands;
}

// Semua gerakan satu musuh. Diisi otomatis dari hasil render Blender oleh EnemyClipImporter.
[CreateAssetMenu(menuName = "Wickbound/Enemy Clips")]
public class EnemyClips : ScriptableObject
{
    [SerializeField] private List<EnemyClip> clips = new List<EnemyClip>();

    public List<EnemyClip> Clips => clips;

    // null kalau gerakan itu tidak ada.
    public EnemyClip Find(string clipName)
    {
        foreach (EnemyClip clip in clips)
        {
            if (clip.name == clipName) return clip;
        }

        return null;
    }
}
