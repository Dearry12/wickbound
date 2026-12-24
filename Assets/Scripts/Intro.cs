using System;
using UnityEngine;

public enum IntroMode { None, Opening, Replay }

// Pembuka setelah New Game: lima adegan di atas The Drip. Adegan terakhir turun tanpa potongan
// sampai ke tempat Kindler terbentuk, lalu kendali diberikan.
// Berjalan setelah CameraFollow, karena selama pembuka kameranya diatur di sini.
[DefaultExecutionOrder(60)]
public class Intro : MonoBehaviour
{
    [Serializable]
    private struct Scene
    {
        public GameObject stage;
        public float startsAt; // sama dengan pergantian bagian di musiknya
        public TextId line;
    }

    // Diisi menu utama sebelum pindah scene. Scene yang dibuka langsung tidak memutar pembuka.
    public static IntroMode Next { get; set; }
    public static bool IsPlaying { get; private set; }

    [SerializeField] private Scene[] scenes;

    [Header("Di dunia")]
    [SerializeField] private KindlerHealth player;
    [SerializeField] private KindlerAnimator body;
    [SerializeField] private CameraFollow cameraFollow;
    [SerializeField] private PowerMoment moment;
    [SerializeField] private ScreenFade fade;
    [SerializeField] private string menuScene = "MainMenu";

    [Header("Tetes terakhir")]
    [SerializeField] private Transform drop;
    [SerializeField] private float landsAt = 44.5f;
    [SerializeField] private float cameraHeight = 37.25f; // panggungnya setinggi ini di atas kamera permainan
    [SerializeField] private float dropLead = 1f;         // kamera mulai turun saat tetesnya sejauh ini di bawah tengah layar
    [SerializeField] private float cameraSpeed = 6f;
    [SerializeField] private float formTime = 0.6f;

    [Header("Layar")]
    [SerializeField] private Transform screen; // selalu di depan kamera
    [SerializeField] private SpriteRenderer curtain;
    [SerializeField] private SpriteRenderer text;
    [SerializeField] private float cutTime = 0.4f;
    [SerializeField] private float textDelay = 0.8f;
    [SerializeField] private float textFade = 0.6f;

    [Header("Lewati")]
    [SerializeField] private HintLine skipLine;
    [SerializeField] private SpriteRenderer skipBar;
    [SerializeField] private float holdTime = 0.8f;
    [SerializeField] private float promptTime = 4f;

    [Header("Tujuan, sekali saja")]
    [SerializeField] private float goalTime = 4f;

    private const float MaxStep = 0.05f;
    private const float MaxWait = 1.5f;

    private IntroMode mode;
    private TimedPart[] parts;
    private Vector3 home;
    private float time;
    private float held;
    private float waited;
    private float promptTimer;
    private int current = -1;
    private bool hasLanded;

    // Detik sejak pembuka dimulai. Dipakai uji dan musik.
    public float Elapsed => time;
    public int CurrentScene => current;

    private void Awake()
    {
        mode = Next;
        Next = IntroMode.None;
        IsPlaying = mode != IntroMode.None;
        foreach (Scene scene in scenes) scene.stage.SetActive(false);
        screen.gameObject.SetActive(IsPlaying);
    }

    private void Start()
    {
        if (!IsPlaying)
        {
            enabled = false;
            return;
        }

        KindlerInput.IsWatching = true;
        player.IsProtected = true;
        body.gameObject.SetActive(false);

        cameraFollow.Snap();
        cameraFollow.enabled = false;
        home = cameraFollow.transform.position;
        cameraFollow.transform.position = home + Vector3.up * cameraHeight;
        promptTimer = promptTime;
        Enter(0);
        Draw();
    }

    private void OnDestroy()
    {
        if (!IsPlaying) return;

        IsPlaying = false;
        KindlerInput.IsWatching = false;
    }

    private void LateUpdate()
    {
        if (fade.IsLeaving) return;

        // Layar masih gelap: tunggu lagunya siap, tetapi tidak selamanya.
        if (time <= 0f && MusicDirector.IsIntroLoading && waited < MaxWait)
        {
            waited += Time.unscaledDeltaTime;
            return;
        }

        // Frame yang tersendat tidak boleh menelan adegannya.
        float delta = Mathf.Min(Time.deltaTime, MaxStep);
        float step = delta;

        // Mengejar atau menunggu lagunya sedikit demi sedikit, supaya pergantian adegan jatuh di ketukannya.
        float music = MusicDirector.IntroPosition;
        if (music >= 0f && !hasLanded) step = Mathf.Clamp(music - time, step * 0.5f, step * 1.5f);
        time += step;

        if (current + 1 < scenes.Length && time >= scenes[current + 1].startsAt) Enter(current + 1);
        if (!hasLanded && time >= landsAt) Land();

        ReadSkip(delta);
        MoveCamera(step);
        Draw();

        if (hasLanded && time >= landsAt + formTime) Finish();
    }

    private void Enter(int index)
    {
        if (current >= 0) scenes[current].stage.SetActive(false);
        current = index;
        scenes[index].stage.SetActive(true);
        parts = scenes[index].stage.GetComponentsInChildren<TimedPart>(true);
        text.sprite = PixelText.Get(GameText.Get(scenes[index].line), TextLook.Story);
    }

    private bool IsLastScene => current == scenes.Length - 1;

    private void MoveCamera(float step)
    {
        if (!IsLastScene) return;

        // Mengikuti tetesnya, tidak lebih tinggi dari awal dan tidak lebih rendah dari ruangannya.
        float goal = Mathf.Clamp(drop.position.y + dropLead, home.y, home.y + cameraHeight);
        Vector3 place = cameraFollow.transform.position;
        place.y = Mathf.Lerp(place.y, goal, 1f - Mathf.Exp(-cameraSpeed * step));
        cameraFollow.transform.position = place;
    }

    private void Draw()
    {
        float start = scenes[current].startsAt;
        float end = IsLastScene ? landsAt : scenes[current + 1].startsAt;
        foreach (TimedPart part in parts) part.Show(time - start);

        // Tirai menutup tepat sebelum pergantian, dan terbuka sesudahnya. Adegan terakhir tidak ditutup.
        float dark = Mathf.Clamp01(1f - (time - start) / cutTime);
        if (!IsLastScene) dark = Mathf.Max(dark, 1f - (end - time) / cutTime);
        curtain.color = new Color(0f, 0f, 0f, Mathf.Clamp01(dark));

        float shown = Mathf.Min(time - start - textDelay, end - time - (IsLastScene ? 2f : cutTime)) / textFade;
        text.color = new Color(1f, 1f, 1f, Mathf.Clamp01(shown));

        Vector3 view = cameraFollow.transform.position;
        screen.position = new Vector3(view.x, view.y, 0f);
    }

    // Ditahan, bukan ditekan, supaya tidak terlewati karena tidak sengaja.
    private void ReadSkip(float step)
    {
        if (KindlerInput.AnyPressed) promptTimer = promptTime;
        promptTimer -= step;

        held = KindlerInput.SkipHeld ? held + step : 0f;
        skipLine.SetAlpha(held > 0f ? 1f : Mathf.Clamp01(promptTimer));
        skipBar.enabled = held > 0f;
        skipBar.transform.localScale = new Vector3(Mathf.Clamp01(held / holdTime), 1f, 1f);

        if (held >= holdTime && !hasLanded) Skip();
    }

    private void Skip()
    {
        time = landsAt;
        if (!IsLastScene) Enter(scenes.Length - 1);
        cameraFollow.transform.position = home;
        Land();
    }

    // Tetesnya sampai: dari situlah Kindler terbentuk.
    private void Land()
    {
        hasLanded = true;
        if (mode == IntroMode.Replay)
        {
            fade.LoadScene(menuScene);
            return;
        }

        body.gameObject.SetActive(true);
        body.PlayForm();
        Vector2 feet = player.GetComponent<Collider2D>().bounds.min;
        EffectPlayer.Play("ember_land", new Vector2(player.transform.position.x, feet.y));
    }

    private void Finish()
    {
        IsPlaying = false;
        KindlerInput.IsWatching = false;
        player.IsProtected = false;
        foreach (Scene scene in scenes) scene.stage.SetActive(false);
        screen.gameObject.SetActive(false);

        cameraFollow.enabled = true;
        cameraFollow.Snap();
        moment.ShowName(TextId.GoalClimb, TextId.GoalRelight, goalTime);
        enabled = false;
    }
}
