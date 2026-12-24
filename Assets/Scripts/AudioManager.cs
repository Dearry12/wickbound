using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// Satu suara beserta cara memutarnya. Muncul di Inspector pada script yang memakainya.
[Serializable]
public class Sound
{
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 0.6f;
    [Range(0f, 0.3f)] public float pitchVariation = 0.06f;

    // Jeda minimum sebelum clip yang sama boleh berbunyi lagi.
    public float minInterval = 0.05f;
}

// Satu tempat untuk memutar semua suara. Script lain cukup memanggil AudioManager.Play(sound).
public class AudioManager : MonoBehaviour
{
    private static AudioManager instance;

    [SerializeField, Range(0f, 1f)] private float masterVolume = 0.8f;
    [SerializeField] private int voiceCount = 10;

    [Header("Ambience")]
    [SerializeField] private AudioClip ambienceClip;
    [SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.25f;

    // Jumlah AudioSource tetap, jadi suara tidak bisa menumpuk tanpa batas.
    private AudioSource[] voices;
    private float[] voiceStart;
    private AudioSource ambience;
    private readonly Dictionary<AudioClip, float> lastPlayed = new Dictionary<AudioClip, float>();

    private void Awake()
    {
        instance = this;

        voices = new AudioSource[voiceCount];
        voiceStart = new float[voiceCount];
        for (int i = 0; i < voiceCount; i++) voices[i] = CreateSource();

        ambience = CreateSource();
        ambience.clip = ambienceClip;
        ambience.loop = true;
        ambience.volume = ambienceVolume * masterVolume;
        ambience.Play();
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void Update()
    {
        // Supaya volume bisa diatur dari Inspector sambil bermain.
        ambience.volume = ambienceVolume * masterVolume;
    }

    // Aman dipanggil walaupun scene tidak punya AudioManager.
    public static void Play(Sound sound)
    {
        if (instance != null && sound.clip != null) instance.PlaySound(sound);
    }

    private void PlaySound(Sound sound)
    {
        // Waktu tanpa skala, karena hit stop menghentikan Time.time.
        float now = Time.unscaledTime;
        if (lastPlayed.TryGetValue(sound.clip, out float last) && now - last < sound.minInterval) return;
        lastPlayed[sound.clip] = now;

        int index = FindVoice();
        voiceStart[index] = now;

        AudioSource voice = voices[index];
        voice.clip = sound.clip;
        voice.volume = sound.volume * masterVolume;
        voice.pitch = 1f + Random.Range(-sound.pitchVariation, sound.pitchVariation);
        voice.Play();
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
