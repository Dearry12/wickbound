using UnityEngine;

// Latihan Burst di ruangan 2, sebelum musuh pertama. Dash meninggalkan bara, jelaga berkumpul menjadi boneka
// tepat di sana, lalu Strike meledakkannya. Setelah tiga kali pintunya terbuka lewat LessonGate.
public class BurstPractice : MonoBehaviour
{
    [SerializeField] private KindlerMovement player;
    [SerializeField] private LessonLog log;
    [SerializeField] private TrainingDummy dummy;
    [SerializeField] private CombatTuning tuning;
    [SerializeField] private Echo echo; // peragaannya, sampai pemain melakukan Dash pertama

    [Header("Tempat latihan")]
    [SerializeField] private float left = 127f;
    [SerializeField] private float right = 140f;
    [SerializeField] private int goal = 3;
    [SerializeField] private float leastWick = 30f; // supaya Dash di sini selalu meninggalkan bara

    [Header("Tulisan")]
    [SerializeField] private WorldText instruction;
    [SerializeField] private WorldText counter;
    [SerializeField] private BurstFormula formula;
    [SerializeField] private float missTime = 2.5f;

    [Header("Burst pertama")]
    [SerializeField] private SpriteRenderer[] sparks; // percik yang berjalan dari bara ke boneka
    [SerializeField] private float linkTime = 1f;
    [SerializeField] private float slowScale = 0.25f;
    [SerializeField] private float slowTime = 1f;

    [SerializeField] private Sound countSound;

    private KindlerWick wick;
    private Ignition ignition;
    private Collider2D dummyBody;
    private float dummyHeight;
    private float missTimer;
    private float linkTimer;
    private Vector2 linkStart;
    private Vector2 linkEnd;
    private float praiseTimer; // rumusnya menyala penuh sebentar setelah berhasil

    public int Count { get; private set; }

    private bool IsDone => Count >= goal;
    private float PlayerX => player.transform.position.x;

    private void Awake()
    {
        wick = player.GetComponent<KindlerWick>();
        ignition = player.GetComponent<Ignition>();
        dummyBody = dummy.GetComponent<Collider2D>();
        dummyHeight = dummy.transform.position.y;
    }

    private void Start()
    {
        dummy.gameObject.SetActive(false);
        if (log.IsDone(Lesson.EmberBurst)) enabled = false; // sudah bisa, misalnya dari simpanan
    }

    private void OnEnable()
    {
        dummy.Struck += OnDummyStruck;
        ignition.Exploded += OnExploded;
    }

    private void OnDisable()
    {
        dummy.Struck -= OnDummyStruck;
        ignition.Exploded -= OnExploded;
        Ember.KeepsBurning = false;
        echo.IsShown = false;
    }

    private void Update()
    {
        ShowLink();
        missTimer -= Time.deltaTime;
        praiseTimer -= Time.unscaledDeltaTime;

        bool isInside = PlayerX >= left - 1f && PlayerX <= right + 2f;
        if (IsDone)
        {
            if (praiseTimer <= 0f) Finish();
            return;
        }

        // Dua yang pertama tanpa buru-buru: baranya tidak padam. Yang ketiga seperti di pertarungan.
        Ember.KeepsBurning = isInside && Count < goal - 1;
        if (isInside && wick.Model.Value < leastWick) wick.Model.Warm(leastWick - wick.Model.Value);

        if (!dummy.gameObject.activeSelf) GatherSoot();
        echo.IsShown = isInside && !dummy.gameObject.activeSelf;
        ShowWords(isInside);
    }

    // Boneka terbentuk tepat di bara pertama, jadi pemain langsung melihat hubungan keduanya.
    private void GatherSoot()
    {
        foreach (Ember ember in Ember.Active)
        {
            float x = ember.transform.position.x;
            if (x < left || x > right || player.IsDashing) continue;

            dummy.gameObject.SetActive(true);
            dummy.PlaceAt(new Vector2(x, dummyHeight));
            EffectPlayer.Play("ash_burst", new Vector2(x, dummyHeight));
            return;
        }
    }

    private void ShowWords(bool isInside)
    {
        if (!isInside)
        {
            Hide();
            return;
        }

        counter.Show($"{Count}/{goal}");
        if (praiseTimer > 0f)
        {
            formula.Show(BurstFormula.Step.All);
            return;
        }

        bool hasEmber = dummy.gameObject.activeSelf && Ember.FindNearest(dummyBody.bounds, tuning.igniteRadius, out _) != null;
        TextId words = hasEmber ? TextId.PracticeStrike : missTimer > 0f ? TextId.NoEmberNear : TextId.PracticeDash;
        instruction.Show(GameText.Get(words));
        formula.Show(hasEmber ? BurstFormula.Step.Strike : BurstFormula.Step.Dash);
    }

    private void OnDummyStruck(bool isBurst)
    {
        if (IsDone) return;

        if (!isBurst)
        {
            missTimer = missTime;
            return;
        }

        Count++;
        missTimer = 0f;
        praiseTimer = Count == 1 ? slowTime + 0.8f : 1.2f;
        AudioManager.Play(countSound);
        counter.Show($"{Count}/{goal}");
        formula.Show(BurstFormula.Step.All);
        instruction.Show("");
        if (Count == 1 && CombatFeel.Instance != null) CombatFeel.Instance.PlayFlash(slowScale, slowTime);
        if (IsDone) log.Finish(Lesson.EmberBurst);
    }

    // Percik dari bara yang meledak ke badan boneka: dua hal ini yang membuat Burst.
    private void OnExploded(Vector2 position, bool isHot)
    {
        if (Count != 1 || linkTimer > 0f || !dummy.gameObject.activeSelf) return;

        linkStart = position + Vector2.down * 0.5f;
        linkEnd = dummyBody.bounds.center + Vector3.up * 0.8f;
        linkTimer = linkTime;
    }

    private void ShowLink()
    {
        linkTimer -= Time.unscaledDeltaTime;
        for (int i = 0; i < sparks.Length; i++)
        {
            float along = Mathf.Repeat((float)i / sparks.Length - linkTimer * 1.5f, 1f);
            sparks[i].enabled = linkTimer > 0f;
            sparks[i].transform.position = PixelArt.Snap(Vector2.Lerp(linkStart, linkEnd, along), PixelArt.World);
        }
    }

    private void Finish()
    {
        EffectPlayer.Play("ash_burst", dummy.transform.position);
        dummy.gameObject.SetActive(false);
        Hide();
        enabled = false;
    }

    private void Hide()
    {
        instruction.Show("");
        counter.Show("");
        formula.Show(BurstFormula.Step.None);
    }
}
