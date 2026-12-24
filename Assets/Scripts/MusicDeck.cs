using UnityEngine;

// Pemutar satu lagu. Kedua lapisannya dimulai di saat yang sama dan terus berjalan bersama;
// yang berubah hanya volumenya, jadi iramanya tidak pernah bergeser.
public class MusicDeck
{
    private const double StartDelay = 0.1; // cukup untuk menyiapkan kedua lapisan sebelum berbunyi

    private readonly AudioSource main;
    private readonly AudioSource top;
    private float topLevel;
    private bool isStarted;
    private bool isPaused;

    public MusicTrack Track { get; private set; }
    public float Level { get; private set; } // 0 hening, 1 penuh
    public float TopLevel => topLevel;
    public AudioSource Main => main;
    public AudioSource Top => top;

    // Detik yang sudah berbunyi, atau -1 kalau belum mulai.
    public float Position => isStarted && main.isPlaying ? (float)main.timeSamples / main.clip.frequency : -1f;

    public MusicDeck(GameObject owner)
    {
        main = CreateSource(owner);
        top = CreateSource(owner);
    }

    public void Load(MusicTrack track)
    {
        Stop();
        Track = track;
        if (track == null) return;

        Prepare(main, track.main, track.loop);
        if (track.top != null) Prepare(top, track.top, track.loop);
    }

    // goal: 1 untuk lagu yang sedang dipilih, 0 untuk yang sedang pergi.
    public void Tick(float goal, bool wantsTop, float volume, float fadeOut, float step)
    {
        if (Track == null) return;
        if (!isStarted && !TryStart()) return;

        Level = Mathf.MoveTowards(Level, goal, step / Mathf.Max(goal > 0f ? Track.fadeIn : fadeOut, 0.01f));
        bool hasTop = Track.top != null;
        topLevel = Mathf.MoveTowards(topLevel, wantsTop && hasTop ? 1f : 0f, step / Mathf.Max(wantsTop ? Track.topIn : Track.topOut, 0.01f));

        // Saat berganti lapisan, jumlah tenaganya dijaga supaya tidak ada lubang di tengahnya.
        float full = volume * Track.volume * Level;
        main.volume = full * (Track.topReplacesMain ? Mathf.Cos(topLevel * Mathf.PI * 0.5f) : 1f);
        top.volume = full * (Track.topReplacesMain ? Mathf.Sin(topLevel * Mathf.PI * 0.5f) : topLevel);

        if (goal <= 0f && Level <= 0f) Stop();
    }

    public void SetPaused(bool value)
    {
        if (value == isPaused || !isStarted) return;

        isPaused = value;
        if (value)
        {
            main.Pause();
            top.Pause();
        }
        else
        {
            main.UnPause();
            top.UnPause();
        }
    }

    public void Stop()
    {
        main.Stop();
        top.Stop();
        Track = null;
        Level = topLevel = 0f;
        isStarted = isPaused = false;
    }

    // Menunggu kedua rekaman siap, lalu menjadwalkannya di detik yang sama.
    private bool TryStart()
    {
        if (!IsReady(Track.main) || (Track.top != null && !IsReady(Track.top))) return false;

        double start = AudioSettings.dspTime + StartDelay;
        main.PlayScheduled(start);
        if (Track.top != null) top.PlayScheduled(start);
        isStarted = true;
        return true;
    }

    private static bool IsReady(AudioClip clip)
    {
        return clip.loadType == AudioClipLoadType.Streaming || clip.loadState == AudioDataLoadState.Loaded;
    }

    private static void Prepare(AudioSource source, AudioClip clip, bool loop)
    {
        source.clip = clip;
        source.loop = loop;
        source.volume = 0f;
        if (clip.loadType != AudioClipLoadType.Streaming) clip.LoadAudioData();
    }

    private static AudioSource CreateSource(GameObject owner)
    {
        var source = owner.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.priority = 0; // musik tidak pernah dikorbankan saat suara lain menumpuk
        return source;
    }
}
