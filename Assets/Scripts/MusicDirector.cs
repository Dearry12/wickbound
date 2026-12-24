using System;
using UnityEngine;

// Memilih lagu dari ruangan, pertarungan, dan cerita. Tidak mengubah apa pun di permainan.
// Di layar judul hanya openingTrack yang diisi.
public class MusicDirector : MonoBehaviour
{
    [Serializable]
    private struct RoomMusic
    {
        public Room room;
        public MusicTrack track;      // kosong: hening
        public Enemy boss;            // boleh kosong
        public MusicTrack bossTrack;  // selama boss itu bertarung
    }

    private const float OpenCutoff = 22000f;

    [SerializeField] private MusicTrack openingTrack; // layar judul
    [SerializeField] private MusicTrack introTrack;
    [SerializeField] private MusicTrack endingTrack;
    [SerializeField] private RoomMusic[] rooms = new RoomMusic[0];

    [Header("Yang dibaca")]
    [SerializeField] private RoomTracker tracker;
    [SerializeField] private KindlerWick wick;
    [SerializeField] private Furnace furnace;
    [SerializeField] private ScreenFade fade;
    [SerializeField] private Vector2 combatRange = new Vector2(9f, 5f);

    [Header("Volume")]
    [SerializeField, Range(0f, 1f)] private float baseVolume = 0.6f; // selalu di bawah efek suara
    [SerializeField] private float fadeOut = 2f;
    [SerializeField] private float leaveTime = 0.4f; // saat layarnya menutup untuk pindah scene
    [SerializeField, Range(0f, 1f)] private float hitDuck = 0.45f;  // saat Ignition Burst
    [SerializeField, Range(0f, 1f)] private float textDuck = 0.35f; // saat kalimat penting tampil
    [SerializeField, Range(0f, 1f)] private float pauseDuck = 0.5f;

    [Header("Fading: dunia teredam")]
    [SerializeField] private float muffledCutoff = 900f;
    [SerializeField] private float muffleTime = 0.8f;
    [SerializeField] private float openTime = 0.15f;

    private static MusicDirector instance;

    private MusicDeck current;
    private MusicDeck leaving;
    private AudioLowPassFilter muffler;
    private float muffle;
    private float quiet;

    // Dibaca pembuka (supaya adegannya mengikuti lagunya) dan pengujian. -1 kalau lagunya belum berbunyi.
    public static float IntroPosition => instance != null && instance.current.Track != null && instance.current.Track == instance.introTrack
        ? instance.current.Position : -1f;

    public static bool IsIntroLoading => instance != null && instance.introTrack != null && IntroPosition < 0f;

    public MusicDeck Current => current;
    public MusicDeck Leaving => leaving;
    public float Muffle => muffle;

    private void Awake()
    {
        instance = this;
        current = new MusicDeck(gameObject);
        leaving = new MusicDeck(gameObject);

        // Setelah AudioSource-nya ada, supaya filternya berlaku untuk semuanya.
        muffler = gameObject.AddComponent<AudioLowPassFilter>();
        muffler.enabled = false;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void Update()
    {
        float step = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        MusicTrack wanted = Choose(out bool wantsTop);
        if (wanted != current.Track && !fade.IsLeaving) Switch(wanted);

        float volume = baseVolume * AudioManager.MusicVolume * (1f - Duck(step));
        current.SetPaused(Intro.IsPlaying && KindlerInput.IsPaused); // adegannya berhenti, lagunya juga
        float goodbye = fade.IsLeaving ? leaveTime : fadeOut;
        current.Tick(fade.IsLeaving ? 0f : 1f, wantsTop, volume, goodbye, step);
        leaving.Tick(0f, false, volume, goodbye, step);
        UpdateMuffle(step);
    }

    private MusicTrack Choose(out bool wantsTop)
    {
        wantsTop = false;
        if (tracker == null) return openingTrack;
        if (Intro.IsPlaying) return introTrack;
        if (furnace.IsLit) return endingTrack;

        foreach (RoomMusic music in rooms)
        {
            if (music.room != tracker.Current) continue;

            if (music.boss is IBoss boss && boss.IsFighting)
            {
                // The Snuffer berganti lapisan di fase gelap. Boss lain memakai lapisan pertarungan.
                wantsTop = !(music.boss is Snuffer snuffer) || snuffer.IsDark;
                return music.bossTrack;
            }

            wantsTop = Enemy.AnyNear(wick.transform.position, combatRange);
            return music.track;
        }

        return current.Track;
    }

    private void Switch(MusicTrack wanted)
    {
        // Yang tadi dipakai sekarang pergi. Kalau lagu yang diminta justru sedang pergi, ia kembali.
        (current, leaving) = (leaving, current);
        if (current.Track != wanted) current.Load(wanted);
    }

    // Mengalah sesaat untuk hantaman besar, kalimat penting, dan menu jeda.
    private float Duck(float step)
    {
        float goal = AudioManager.Duck * hitDuck;
        if (PowerMoment.IsShowing) goal = Mathf.Max(goal, textDuck);
        if (KindlerInput.IsPaused) goal = Mathf.Max(goal, pauseDuck);
        quiet = Mathf.MoveTowards(quiet, goal, step / (goal > quiet ? 0.08f : 0.6f));
        return quiet;
    }

    private void UpdateMuffle(float step)
    {
        if (wick == null) return;

        bool isFading = wick.Model.State == WickState.Fading && !Intro.IsPlaying && !furnace.IsLit;
        muffle = Mathf.MoveTowards(muffle, isFading ? 1f : 0f, step / (isFading ? muffleTime : openTime));
        muffler.enabled = muffle > 0f;
        muffler.cutoffFrequency = OpenCutoff * Mathf.Pow(muffledCutoff / OpenCutoff, muffle);
    }
}
