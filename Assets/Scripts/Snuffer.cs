using System;
using UnityEngine;

// Boss pertama: Kindler tua yang menolak dibakar. Senjatanya tudung pemadam raksasa.
// Fase 1 punya pola tetap yang bisa dipelajari: Hantam, Sapu, lalu jeda untuk bernapas.
public class Snuffer : Enemy
{
    private enum State { Waiting, Walk, SlamWindup, Slam, Stuck, SweepWindup, Sweep, HoodReturn, Breather }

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

    [Header("Setelah kalah")]
    [SerializeField] private GameObject[] removeOnDefeat;

    // Seberapa tinggi tudung di atas Kindler yang sedang berada di atas kepalanya.
    private const float HighSlamGap = 2.5f;

    private static readonly Color BodyColor = new Color(0.30f, 0.27f, 0.25f);
    private static readonly Color HoodColor = new Color(0.20f, 0.19f, 0.18f);
    private static readonly Color WarningColor = new Color(0.85f, 0.87f, 0.89f);
    private static readonly Color StuckColor = new Color(0.42f, 0.48f, 0.55f);

    private State state;
    private int patternStep;
    private float stateDuration;
    private bool awake;
    private bool targetLocked;
    private float lockedX;
    private float slamHeight;
    private bool slamsFromHigh;
    private float sweepDirection;
    private Vector2 hoodFrom;
    private Vector2 hoodTo;

    // Tudung menghantam tanah. Didengarkan oleh suara.
    public event Action Slammed;

    // Dibaca oleh UI: sudah melihat pemain dan belum kalah.
    public bool IsFighting => awake && Health > 0;

    protected override bool CanBeKnockedBack => false;
    protected override bool StaysDefeated => true;

    private float GroundY => BodyBounds.min.y;
    // Kindler yang memantul di atas kepalanya juga harus bisa dihantam.
    private bool TargetIsOverhead => TargetPosition.y > BodyBounds.max.y;
    private float HoodHalfHeight => hood.bounds.extents.y;
    private Vector2 HoodRest => new Vector2(body.position.x, BodyBounds.max.y + HoodHalfHeight);

    // 0 di awal keadaan, 1 di akhir.
    private float Progress => stateDuration <= 0f ? 1f : Mathf.Clamp(1f - stateTimer / stateDuration, 0f, 1f);

    protected override void Awake()
    {
        base.Awake();
        PlaceHood(HoodRest);
    }

    protected override void Think()
    {
        float toTarget = TargetPosition.x - body.position.x;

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

    private void ReturnHood()
    {
        hoodFrom = hood.transform.position;
        Begin(State.HoodReturn, hoodReturnTime);
    }

    private void Begin(State next, float duration)
    {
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
        hood.enabled = true;
        Begin(State.Waiting, 0f);
        PlaceHood(HoodRest);
    }

    protected override void OnDefeated()
    {
        hood.enabled = false;

        foreach (GameObject item in removeOnDefeat)
        {
            if (item != null) item.SetActive(false);
        }
    }

    protected override Color StateColor()
    {
        bool open = state == State.Stuck || state == State.Breather;
        return open ? StuckColor : BodyColor;
    }

    private Color HoodStateColor()
    {
        switch (state)
        {
            case State.SlamWindup:
            case State.SweepWindup:
                if (targetLocked) return Color.white;
                return Color.Lerp(HoodColor, WarningColor, 0.6f * Progress);
            case State.Slam:
            case State.Sweep:
                return Color.white;
            case State.Stuck:
                return StuckColor;
            default:
                return HoodColor;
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