using System;
using System.Collections.Generic;
using UnityEngine;

// Isi file simpanan. Semua field harus public supaya bisa diubah JsonUtility menjadi JSON.
[Serializable]
public class SaveData
{
    public bool hasProgress;
    public Vector2 checkpoint;
    public List<string> litBraziers = new List<string>();
    public List<string> brokenKnots = new List<string>();
    public bool bossDefeated;

    // Pengaturan, bukan progres: tetap sama saat memulai permainan baru.
    public float volume = 0.8f;
}
