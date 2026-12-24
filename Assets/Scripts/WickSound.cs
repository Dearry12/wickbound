using UnityEngine;

// Menerjemahkan Wick dan bara menjadi suara. Hanya membaca, seperti WickLight.
// Bara berderak lalu memudar bersama umurnya. Saat Fading, dunia teredam dan api terdengar dekat.
public class WickSound : MonoBehaviour
{
    // Di atas batas pendengaran: filter tidak lagi mengubah apa pun.
    private const float OpenCutoff = 22000f;

    [SerializeField] private KindlerWick wick;
    [SerializeField] private AudioManager audioManager;

    [Header("Rekaman yang diulang")]
    [SerializeField] private AudioClip emberCrackle;
    [SerializeField] private AudioClip fireBreath;
    [SerializeField, Range(0f, 1f)] private float crackleVolume = 0.5f;
    [SerializeField, Range(0f, 1f)] private float breathVolume = 0.45f;

    [Header("Fading")]
    [SerializeField] private float muffledCutoff = 1100f;
    [SerializeField] private float muffleTime = 0.8f;
    [SerializeField] private float openTime = 0.15f;

    private AudioLowPassFilter muffler;
    private AudioSource crackle;
    private AudioSource breath;
    private float muffle; // 0 jernih, 1 teredam penuh

    // Start, bukan Awake: filter hanya bisa dipasang setelah AudioManager membuat AudioSource-nya.
    private void Start()
    {
        muffler = audioManager.gameObject.AddComponent<AudioLowPassFilter>();
        crackle = CreateLoop(emberCrackle);
        breath = CreateLoop(fireBreath);
        Apply();
    }

    private void Update()
    {
        bool isFading = wick.Model.State == WickState.Fading;

        // Meredam perlahan, tetapi Burst membukanya lagi dalam satu ketukan.
        float duration = isFading ? muffleTime : openTime;
        muffle = Mathf.MoveTowards(muffle, isFading ? 1f : 0f, Time.deltaTime / duration);
        Apply();
    }

    private void Apply()
    {
        muffler.enabled = muffle > 0f;
        // Telinga mendengar nada secara berlipat, jadi perpindahannya juga berlipat.
        muffler.cutoffFrequency = OpenCutoff * Mathf.Pow(muffledCutoff / OpenCutoff, muffle);

        breath.volume = breathVolume * muffle * AudioManager.EffectsVolume;
        crackle.volume = crackleVolume * Ember.Glow * AudioManager.EffectsVolume;
    }

    private AudioSource CreateLoop(AudioClip clip)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.clip = clip;
        source.loop = true;
        source.volume = 0f;
        source.Play();
        return source;
    }
}
