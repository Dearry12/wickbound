using System;
using UnityEngine;

// Boss pertama: Kindler tua yang menolak dibakar. Senjatanya tudung pemadam raksasa.
// Fase 1 punya pola tetap yang bisa dipelajari: Hantam, Sapu, lalu jeda untuk bernapas.
// Fase 2: ia memadamkan arena, dan hanya Burst yang melukainya. Setiap Burst mengurangi satu ruas barnya,
// baik di badannya maupun di pelita, karena cahayanya juga membakarnya. Di ruas terakhir ia berlutut,
// lalu satu Burst atau Heavy Strike mengakhiri pertarungan.
public class Snuffer : Enemy, IBoss
{
    private enum State { Waiting, Walk, SlamWindup, Slam, Stuck, SweepWindup, Sweep, HoodReturn, Breather, Darken, Collapse, Kneel }

    [Header("Tudung")]
    [SerializeField] private SpriteRenderer hood;
    [SerializeField] private float hoodLift = 4f;
    [SerializeField] private float emberSnuffRadius = 2.5f;

    [Header("Jarak")]
    [SerializeField] private float wakeRange = 10f;
    [SerializeField] private float slamRange = 7f;
    [SerializeField] private float sweepLength = 5f;
    [SerializeField] private float walkSpeed = 1.5f;

    [Header("Waktu")]
    [SerializeField] private float slamWindupTime = 0.90f;
    [SerializeField] private float sweepWindupTime = 0.70f;
    [SerializeField] private float signalTime = 0.15f;
    [SerializeField] private float slamTime = 0.12f;
    [SerializeField] private float stuckTime = 1.6f;
    [SerializeField] private float sweepTime = 0.30f;
    [SerializeField] private float hoodReturnTime = 0.5f;
    [SerializeField] private float walkTime = 1f;
    [SerializeField] private float breatherTime = 1.2f;

    [Header("Fase 2 (tanpa Arena, boss kalah di akhir fase 1)")]
    [SerializeField] private ArenaLights arena;
    [SerializeField] private float darkenTime = 1.2f;
    [SerializeField] private float darkPauseScale = 0.85f; // jeda lebih pendek, aba-aba tetap sama
    [SerializeField] private float collapseTime = 0.5f;    // sebelum benar-benar bisa dilukai
    [SerializeField] private float kneelTime = 4f;
    [SerializeField] private int darkSegments = 5; // yang terakhir adalah pukulan penutupnya
    [SerializeField] private int segmentHealth = 4; // sama dengan kerusakan satu Burst
    [SerializeField] private float recoilSpeed = 5f;
    [SerializeField] private float recoilTime = 0.06f;

    [Header("Setelah kalah")]
    [SerializeField] private SnufferFarewell farewell;
    [SerializeField] private GameObject[] removeOnDefeat;

    // Seberapa tinggi tudung di atas Kindler yang sedang berada di atas kepalanya.
    private const float HighSlamGap = 2.5f;

    // Memadamkan arena juga memadamkan semua bara.
    private const float ArenaWidth = 60f;

    // Tinggi kotak kena pukulnya saat berlutut, dibanding saat berdiri.
    private const float KneelHeight = 0.6f;

    private State state;
    private int patternStep;
    private float stateDuration;
    private bool awake;
    private bool targetLocked;
    private float lockedX;
    private float slamHeight;
    private bool isDark;
    private int unlitLamps;
    private bool isRising;
    private float standingHeight;
    private bool slamsFromHigh;
    private float sweepDirection;
    private Vector2 hoodFrom;
    private Vector2 hoodTo;

    // Tudung menghantam tanah. Didengarkan oleh suara.
    public event Action Slammed;

    // Dibaca oleh UI: sudah melihat pemain dan belum kalah.
    public TextId Title => TextId.Snuffer;
    public bool IsFighting => awake && Health > 0;

    // Isi bar boss. Di fase 2 barnya penuh lagi, terbagi dalam ruas, dan ruas terakhir menunggu pukulan penutup.
    public float Remaining => isDark ? (LastSegment + DarkLeft) / DarkTotal : (float)Health / MaxHealth;
    public int Segments => isDark ? darkSegments : 0;
    public TextId Advice => !isDark || state == State.Darken ? TextId.None : IsKneeling ? TextId.BossFinish : TextId.BossNeedsBurst;

    private float DarkTotal => darkSegments * segmentHealth;
    private float LastSegment => segmentHealth;
    private float DarkLeft => IsKneeling ? 0f : Health;
    private bool IsKneeling => state == State.Collapse || state == State.Kneel;
    protected override int NextPhaseHealth => IsKneeling ? 1 : (darkSegments - 1) * segmentHealth;

    // Fase 2: arenanya sudah ia padamkan.
    public bool IsDark => isDark;

    protected override bool IsStriking =>
        state == State.SlamWindup || state == State.Slam || state == State.SweepWindup || state == State.Sweep;

    protected override bool CanBeKnockedBack => false;
    protected override bool StaysDefeated => true;

    private float GroundY => BodyBounds.min.y;
    // Kindler yang memantul di atas kepalanya juga harus bisa dihantam.
    private bool TargetIsOverhead => TargetPosition.y > BodyBounds.max.y;
    private float HoodHalfHeight => hood.bounds.extents.y;
    private Vector2 HoodRest => new Vector2(body.position.x, BodyBounds.max.y + HoodHalfHeight);

    // 0 di awal keadaan, 1 di akhir.
    private float Progress => stateDuration <= 0f ? 1f : Mathf.Clamp(1f - stateTimer / stateDuration, 0f, 1f);

    public override string Pose
    {
        get
        {
            switch (state)
            {
                case State.Walk: return "walk";
                case State.SlamWindup: return "slam_windup";
                case State.Slam: return "slam";
                case State.Stuck: return "stuck";
                case State.SweepWindup: return "sweep_windup";
                case State.Sweep: return "sweep";
                case State.HoodReturn: return isRising ? "rise" : "return";
                case State.Darken: return "slam_windup";
                case State.Collapse: return "collapse";
                case State.Kneel: return "kneel";
                default: return "breather";
            }
        }
    }

    public override float PoseProgress => Progress;

    // Setelah kalah di arenanya, SnufferFarewell yang melanjutkan gambarnya.
    public override bool PlaysDeath => farewell == null;

    // Lebih terang hanya untuk saat ia benar-benar bisa dilukai.
    protected override Color PoseTint => IsOpen ? Open : Color.clear;
    private bool IsOpen => isDark ? state == State.Kneel : state == State.Stuck || state == State.Breather;

    // Menghadap pemain, kecuali selama serangannya berjalan.
    private void Turn(float toTarget)
    {
        if (state == State.SweepWindup) Facing = sweepDirection;
        bool committed = state == State.Slam || state == State.Stuck || state == State.SweepWindup || state == State.Sweep || IsYielding;
        if (!committed && Mathf.Abs(toTarget) > 0.3f) Facing = Mathf.Sign(toTarget);
    }

    protected override void Awake()
    {
        base.Awake();
        standingHeight = transform.localScale.y;
        PlaceHood(HoodRest);
    }

    protected override void Think()
    {
        float toTarget = TargetPosition.x - body.position.x;

        if (isDark && !IsYielding) FeelLamps();
        Turn(toTarget);

        switch (state)
        {
            case State.Waiting:
                SetHorizontalSpeed(0f);
                PlaceHood(HoodRest);
                if (Mathf.Abs(toTarget) <= wakeRange)
                {
                    awake = true;
                    Decide(toTarget);
                }
                break;

            case State.Walk:
                SetHorizontalSpeed(Mathf.Sign(toTarget) * walkSpeed);
                PlaceHood(HoodRest);
                if (stateTimer <= 0f || Mathf.Abs(toTarget) <= slamRange) Decide(toTarget);
                break;

            case State.SlamWindup:
                SlamWindup();
                break;

            case State.Slam:
                PlaceHood(Vector2.Lerp(hoodFrom, hoodTo, Progress));
                if (slamsFromHigh) HitPlayerInArea(hood.bounds.center, hood.bounds.size, Mathf.Sign(TargetPosition.x - hoodTo.x));
                if (stateTimer <= 0f) Impact();
                break;

            case State.Stuck:
                // Tudung tersangkut: inilah celah untuk menyerang.
                if (stateTimer <= 0f) ReturnHood();
                break;

            case State.SweepWindup:
                SweepWindup();
                break;

            case State.Sweep:
                PlaceHood(Vector2.Lerp(hoodFrom, hoodTo, Progress));
                HitPlayerInArea(hood.bounds.center, hood.bounds.size, sweepDirection);
                if (stateTimer <= 0f) ReturnHood();
                break;

            case State.HoodReturn:
                PlaceHood(Vector2.Lerp(hoodFrom, HoodRest, Progress));
                if (stateTimer <= 0f) Decide(toTarget);
                break;

            case State.Breather:
                // Jeda kedua untuk menyerang, setelah Sapu.
                SetHorizontalSpeed(0f);
                PlaceHood(HoodRest);
                if (stateTimer <= 0f) Decide(toTarget);
                break;

            case State.Darken:
                Darken();
                break;

            case State.Collapse:
                SetHorizontalSpeed(0f);
                PlaceHood(Vector2.Lerp(hoodFrom, hoodTo, Progress));
                if (stateTimer <= 0f) Begin(State.Kneel, kneelTime);
                break;

            case State.Kneel:
                if (stateTimer <= 0f) Rise();
                break;
        }

        hood.color = HoodStateColor();
    }

    // Urutan tetap: Hantam, Sapu, jeda. Pemain bisa menghafalnya.
    private void Decide(float toTarget)
    {
        if (Mathf.Abs(toTarget) > slamRange)
        {
            Begin(State.Walk, walkTime);
            return;
        }

        switch (patternStep)
        {
            case 0:
                Begin(State.SlamWindup, slamWindupTime);
                break;
            case 1:
                sweepDirection = Mathf.Sign(toTarget);
                Begin(State.SweepWindup, sweepWindupTime);
                break;
            default:
                Begin(State.Breather, breatherTime);
                break;
        }

        patternStep = (patternStep + 1) % 3;
    }

    private void SlamWindup()
    {
        SetHorizontalSpeed(0f);

        // Tudung mengikuti pemain di udara, lalu berhenti saat menjadi putih.
        if (!targetLocked)
        {
            slamsFromHigh = TargetIsOverhead;
            slamHeight = GroundY + hoodLift;
            if (slamsFromHigh) slamHeight = Mathf.Max(slamHeight, TargetPosition.y + HighSlamGap);
        }

        if (!targetLocked && stateTimer <= signalTime)
        {
            targetLocked = true;
            lockedX = TargetPosition.x;
        }

        float x = targetLocked ? lockedX : TargetPosition.x;
        Vector2 above = new Vector2(x, slamHeight);
        PlaceHood(Vector2.Lerp(hood.transform.position, above, 0.2f));

        if (stateTimer > 0f) return;

        hoodFrom = above;
        hoodTo = new Vector2(lockedX, GroundY + HoodHalfHeight);
        Begin(State.Slam, slamTime);
    }

    private void Impact()
    {
        PlaceHood(hoodTo);
        HitPlayerInArea(hood.bounds.center, hood.bounds.size, Mathf.Sign(TargetPosition.x - hoodTo.x));

        // Bara di bawah tudung padam. Pemain harus menaruh bara di luar jangkauannya.
        Ember.ExtinguishWithin(hoodTo, emberSnuffRadius);

        if (CombatFeel.Instance != null) CombatFeel.Instance.PlayImpact();
        EffectPlayer.Play("snuffer_slam", new Vector2(hoodTo.x, GroundY));
        Slammed?.Invoke();
        Begin(State.Stuck, stuckTime);
    }

    private void SweepWindup()
    {
        SetHorizontalSpeed(0f);

        if (!targetLocked && stateTimer <= signalTime)
        {
            targetLocked = true;
            sweepDirection = Mathf.Sign(TargetPosition.x - body.position.x);
        }

        // Tudung ditarik ke samping, rendah di atas tanah.
        Vector2 start = new Vector2(body.position.x + sweepDirection * 1.5f, GroundY + HoodHalfHeight);
        PlaceHood(Vector2.Lerp(hood.transform.position, start, 0.25f));

        if (stateTimer > 0f) return;

        hoodFrom = start;
        hoodTo = start + Vector2.right * (sweepDirection * sweepLength);
        Begin(State.Sweep, sweepTime);
    }

    // Setiap pelita yang menyala membakarnya sebesar satu Burst.
    private void FeelLamps()
    {
        int lit = unlitLamps - arena.UnlitCount;
        unlitLamps = arena.UnlitCount;
        bool isLast = arena.AllLit || lit * segmentHealth >= Health;
        if (lit > 0) Wither(lit * segmentHealth);
        if (isLast) BeginCollapse();
    }

    // Nyawa fase 1 habis: ia tidak kalah, tetapi mulai memadamkan arena.
    // Nyawa fase 2 habis: ia berlutut, dan pukulan berikutnya yang mengalahkannya.
    protected override bool TryStartNextPhase()
    {
        if (arena == null || state == State.Kneel) return false;

        if (isDark)
        {
            BeginCollapse();
            return true;
        }

        isDark = true;
        awake = true; // juga kalau dihabisi dari jauh sebelum sempat bangun
        hoodFrom = hood.transform.position;
        hoodTo = new Vector2(body.position.x, GroundY + hoodLift + HoodHalfHeight);
        Begin(State.Darken, darkenTime);
        return true;
    }

    // Tudung diangkat tinggi, lalu semua api di arena padam bersamaan.
    private void Darken()
    {
        SetHorizontalSpeed(0f);
        PlaceHood(Vector2.Lerp(hoodFrom, hoodTo, Progress));
        if (stateTimer > 0f) return;

        arena.PutOutAll();
        unlitLamps = arena.UnlitCount;
        EffectPlayer.Play("snuff_wave", hood.transform.position);
        Ember.ExtinguishWithin(body.position, ArenaWidth);
        if (CombatFeel.Instance != null) CombatFeel.Instance.PlayImpact();
        Slammed?.Invoke();
        patternStep = 0;
        ReturnHood();
    }

    // Keadaan yang tidak boleh dipotong oleh pelita terakhir. Saat Darken, pelitanya memang belum padam.
    private bool IsYielding => state == State.Darken || state == State.Collapse || state == State.Kneel;

    private void BeginCollapse()
    {
        SetKneeling(true);
        float side = TargetPosition.x >= body.position.x ? -1f : 1f; // tudung jatuh di sisi jauh
        hoodFrom = hood.transform.position;
        hoodTo = new Vector2(body.position.x + side * 2.5f, GroundY + HoodHalfHeight);
        Begin(State.Collapse, collapseTime);
    }

    // Kesempatannya terlewat: satu pelita padam dan satu ruas pulih, jadi satu Burst lagi membuatnya berlutut.
    private void Rise()
    {
        SetKneeling(false);
        arena.PutOutNearest(body.position);
        unlitLamps = arena.UnlitCount;
        SetHealth(segmentHealth);
        patternStep = 0;
        ReturnHood();
        isRising = true;
    }

    private void SetKneeling(bool kneels)
    {
        float height = kneels ? standingHeight * KneelHeight : standingHeight;
        Vector3 scale = transform.localScale;

        // Kaki tetap di lantai saat tingginya berubah.
        transform.position += Vector3.up * ((height - scale.y) * 0.5f);
        scale.y = height;
        transform.localScale = scale;
        Physics2D.SyncTransforms();
    }

    // Dalam gelap hanya Burst yang menembusnya. Saat berlutut, Heavy Strike juga.
    protected override bool CanBeHurtBy(bool isBurst, HitKind kind)
    {
        if (!isDark) return true;
        if (state == State.Darken || state == State.Collapse) return false;
        return isBurst || (state == State.Kneel && kind == HitKind.Heavy);
    }

    // Strike memantul: Kindler terdorong sedikit. Di udara tidak, supaya Plunge tetap memantul ke atas.
    protected override void OnDeflected(float direction, bool isBurst)
    {
        var movement = target.GetComponent<KindlerMovement>();
        if (!isBurst && movement.IsGrounded) movement.Knockback(new Vector2(-direction * recoilSpeed, 0f), recoilTime);
    }

    private void ReturnHood()
    {
        hoodFrom = hood.transform.position;
        Begin(State.HoodReturn, hoodReturnTime);
    }

    private void Begin(State next, float duration)
    {
        bool isPause = next == State.Stuck || next == State.Breather || next == State.HoodReturn;
        if (isDark && isPause) duration *= darkPauseScale;

        isRising = false;
        state = next;
        stateTimer = duration;
        stateDuration = duration;
        targetLocked = false;

        if (next == State.SlamWindup || next == State.SweepWindup) AnnounceTelegraph();
        if (next == State.Sweep) AnnounceAttack();
    }

    protected override bool Threatens(Bounds player, float seconds)
    {
        Bounds attack = hood.bounds;

        switch (state)
        {
            // Hantaman hanya mengenai di tempat tudung jatuh, di akhir gerakannya.
            case State.SlamWindup:
                if (!targetLocked) return false;
                if (slamsFromHigh) return stateTimer <= seconds && Sweeps(attack, Vector2.down * (slamHeight - GroundY), player);
                if (stateTimer + slamTime > seconds) return false;
                attack.center = new Vector2(lockedX, GroundY + HoodHalfHeight);
                return Sweeps(attack, Vector2.zero, player);

            case State.Slam:
                if (stateTimer > seconds) return false;
                if (slamsFromHigh) return Sweeps(attack, hoodTo - (Vector2)attack.center, player);
                attack.center = hoodTo;
                return Sweeps(attack, Vector2.zero, player);

            case State.SweepWindup:
                if (!targetLocked || stateTimer > seconds) return false;
                return Sweeps(attack, Vector2.right * (sweepDirection * sweepLength * (seconds - stateTimer) / sweepTime), player);

            case State.Sweep:
                return Sweeps(attack, Vector2.right * (sweepDirection * sweepLength * Mathf.Min(seconds, stateTimer) / sweepTime), player);

            default:
                return false;
        }
    }

    protected override void OnBurst()
    {
        // Burst tidak membatalkan serangan boss. Ia terlalu besar untuk itu.
    }

    protected override void OnRevive()
    {
        awake = false;
        patternStep = 0;
        LeaveDarkness();
        transform.position = startPosition; // berdiri lagi menggeser posisinya
        hood.enabled = true;
        Begin(State.Waiting, 0f);
        PlaceHood(HoodRest);
    }

    protected override void OnDefeated()
    {
        hood.enabled = false;

        // awake berarti baru saja kalah. Dari simpanan, tungkunya langsung terbuka.
        if (awake && farewell != null)
        {
            SetKneeling(false);
            farewell.Begin(transform.position, removeOnDefeat);
            LeaveDarkness();
            return;
        }

        LeaveDarkness();
        foreach (GameObject item in removeOnDefeat)
        {
            if (item != null) item.SetActive(false);
        }
    }

    private void LeaveDarkness()
    {
        isDark = false;
        if (arena == null) return;

        SetKneeling(false);
        arena.Restore();
    }

    // Warna campuran untuk gambar tudung, sama seperti PoseTint.
    private Color HoodStateColor()
    {
        switch (state)
        {
            case State.SlamWindup:
            case State.SweepWindup:
                return Danger(targetLocked ? 0.8f : 0.35f * Progress);
            case State.Slam:
            case State.Sweep:
                return Danger(0.6f);
            case State.Stuck:
                return isDark ? Color.clear : Open;
            default:
                return Color.clear;
        }
    }

    private void PlaceHood(Vector2 position)
    {
        hood.transform.position = position;
        hood.transform.rotation = Quaternion.identity;
    }

    private void SetHorizontalSpeed(float speed)
    {
        body.linearVelocity = new Vector2(speed, body.linearVelocity.y);
    }
}