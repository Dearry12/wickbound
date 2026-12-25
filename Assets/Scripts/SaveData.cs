using System;
using System.Collections.Generic;
using UnityEngine;

// Isi file simpanan. Semua field harus public supaya bisa diubah JsonUtility menjadi JSON.
[Serializable]
public class SaveData
{
    // Versi tata letak level. Simpanan dari level lama menunjuk ke tempat yang sudah tidak ada.
    // Harus 0 di sini: file lama tidak punya field ini, jadi terbaca sebagai 0.
    public const int CurrentLevel = 2;
    public int level;

    public bool hasProgress;
    public Vector2 checkpoint;
    public List<string> litBraziers = new List<string>();
    public List<string> brokenKnots = new List<string>();
    public bool bossDefeated;
    public bool taperDefeated;                          // The First Taper
    public List<string> warmEffigies = new List<string>(); // warga tersembunyi yang sudah dihangatkan
    public List<string> weapons = new List<string>(); // kosong di simpanan lama: hanya Taper
    public string weapon = "";                        // yang sedang dipegang
    public List<string> lessons = new List<string>(); // yang sudah pernah diajarkan, lihat LessonLog

    // Aturan pelajaran. Di simpanan dengan aturan lama, gerakan yang terpakai tanpa sengaja tercatat sudah bisa.
    // Harus 0 di sini, sama seperti level.
    public const int CurrentLessonRules = 1;
    public int lessonRules;

    public int bursts;                                // jumlah Ignition Burst, lihat BurstMarks

    // Pengaturan, bukan progres: tetap sama saat memulai permainan baru.
    public float volume = 0.8f; // efek suara. Namanya tetap, supaya simpanan lama terbaca.
    public float musicVolume = -1f; // -1: belum pernah diatur, jadi mengikuti volume
    public bool vibration = true;
    public bool hints = true;
    public bool reduceFlashes; // tanpa getaran kamera dan kilatan terang

    // Simpanan dari level enam ruangan: tungkunya sama, tetapi letaknya sudah pindah.
    // Tidak ikut ditulis ke file.
    [NonSerialized] public bool hasOldCheckpoint;

    public float MusicVolume => musicVolume < 0f ? volume : musicVolume;
}
