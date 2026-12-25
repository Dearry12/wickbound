using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// Satu suara beserta cara memutarnya. Muncul di Inspector pada script yang memakainya.
[Serializable]
public class Sound
{
    // Beberapa rekaman untuk satu kejadian, dipilih acak supaya tidak terdengar berulang.
    public AudioClip[] clips;
    [Range(0f, 1f)] public float volume = 0.6f;
    [Range(0f, 0.3f)] public float pitchVariation = 0.06f;

    // Jeda minimum sebelum suara yang sama boleh berbunyi lagi.
    public float minInterval = 0.05f;

    // Seberapa jauh ambience mengalah sesaat, supaya hantaman terasa lebih besar.
    [Range(0f, 1f)] public float duck;

    // Tetap jelas saat Fading meredam suara lain. Dipakai musuh, supaya aba-abanya terdengar.
    public bool staysClear;
}

// Satu tempat untuk memutar semua suara. Script lain cukup memanggil AudioManager.Play(sound).
public class AudioManager : MonoBehaviour
{
    private static AudioManager instance;

    [SerializeField, Range(0f, 1f)] private float masterVolume = 0.8f;

    // Pilihan pemain di Settings. Dibaca juga oleh WickSound.
    public static float EffectsVolume => GameSave.Data.volume;
    public static float MusicVolume => GameSave.Data.MusicVolume;

    // Seberapa jauh suara latar sedang mengalah. Dibaca juga oleh musik.
    public static float Duck => instance != null ? instance.duck : 0f;
    [SerializeField] private int voiceCount = 14;

    [Header("Ambience")]
    [SerializeField] private AudioClip ambienceClip;
    [SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.25f;
    [SerializeField] private float duckRecovery = 0.5f; // detik sampai ambience kembali penuh

    // Jumlah AudioSource tetap, jadi suara tidak bisa menumpuk tanpa batas.
    private AudioSource[] voices;
    private float[] voiceStart;
    private AudioSource ambience;
    private float duck; // 0 ambience penuh, 1 hening

    // Dikenali dari rekaman pertamanya, jadi dua Ashling tidak membunyikan suara yang sama bersamaan.
    private readonly Dictionary<AudioClip, float> lastPlayed = new Dictionary<AudioClip, float>();
    private readonly Dictionary<AudioClip, int> lastVariation = new Dictionary<AudioClip, int>();

    private void Awake()
    {
        instance = this;

        voices = new AudioSource[voiceCount];
        voiceStart = new float[voiceCount];
        for (int i = 0; i < voiceCount; i++) voices[i] = CreateSource();

        ambience = CreateSource();
        ambience.clip = ambienceClip;
        ambience.loop = true;
        ambience.volume = ambienceVolume * masterVolume * MusicVolume;
        ambience.Play();
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void Update()
    {
        duck = Mathf.MoveTowards(duck, 0f, Time.unscaledDeltaTime / duckRecovery);
        ambience.volume = ambienceVolume * masterVolume * MusicVolume * (1f - duck);
    }

    // Aman dipanggil walaupun scene tidak punya AudioManager, atau suaranya belum diisi.
    // pitch: 1 seperti rekamannya, lebih besar terdengar lebih kecil dan cepat.
    public static void Play(Sound sound, float pitch = 1f)
    {
        if (instance != null && sound?.clips != null && sound.clips.Length > 0) instance.PlaySound(sound, pitch);
    }

    private void PlaySound(Sound sound, float pitch)
    {
        // Waktu tanpa skala, karena hit stop menghentikan Time.time.
        float now = Time.unscaledTime;
        if (lastPlayed.TryGetValue(sound.clips[0], out float last) && now - last < sound.minInterval) return;
        lastPlayed[sound.clips[0]] = now;

        duck = Mathf.Max(duck, sound.duck);

        int index = FindVoice();
        voiceStart[index] = now;

        AudioSource voice = voices[index];
        voice.clip = ChooseClip(sound.clips);
        voice.bypassEffects = sound.staysClear;
        voice.volume = sound.volume * masterVolume * EffectsVolume;
        voice.pitch = pitch * (1f + Random.Range(-sound.pitchVariation, sound.pitchVariation));
        voice.Play();
    }

    // Acak, tetapi tidak pernah rekaman yang sama dua kali berturut-turut.
    private AudioClip ChooseClip(AudioClip[] clips)
    {
        int index = Random.Range(0, clips.Length);
        if (clips.Length > 1 && lastVariation.TryGetValue(clips[0], out int last) && index == last)
        {
            index = (index + 1) % clips.Length;
        }

        lastVariation[clips[0]] = index;
        return clips[index];
    }

    // Yang sedang diam, atau yang paling lama berbunyi kalau semuanya terpakai.
    private int FindVoice()
    {
        int oldest = 0;
        for (int i = 0; i < voices.Length; i++)
        {
            if (!voices[i].isPlaying) return i;
            if (voiceStart[i] < voiceStart[oldest]) oldest = i;
        }

        return oldest;
    }

    private AudioSource CreateSource()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f; // 2D: sama keras di mana pun kamera berada
        return source;
    }
}
