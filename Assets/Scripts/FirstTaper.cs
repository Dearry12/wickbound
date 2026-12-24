using System;
using UnityEngine;

// Gema abu dari Kindler pertama. Bertarung dengan gerakan yang sama seperti pemain:
// tebasan, Dash tembus, dan Pass the Flame yang meninggalkan api dingin.
// Setelah kalah ia berlutut, lalu menunjuk ke atas.
public class FirstTaper : Enemy, IBoss
{
    private enum State { Waiting, Walk, StrikeWindup, Strike, DashWindup, Dash, PassWindup, Leap, Recover }

    [Header("Jarak")]
    [SerializeField] private float wakeRange = 9f;
    [SerializeField] private float walkSpeed = 3f;
    [SerializeField] private float strikeRange = 3.2f;
    [SerializeField] private float strikeStep = 2.4f;
    [SerializeField] private float dashLength = 8f;
    [SerializeField] private float leapLength = 5f;
    [SerializeField] private Vector2 slashSize = new Vector2(2.2f, 1.6f);

    [Header("Waktu")]
    [SerializeField] private float strikeWindupTime = 0.55f;
    [SerializeField] private float strikeTime = 0.22f;
    [SerializeField] private float dashWindupTime = 0.65f;
    [SerializeField] private float dashTime = 0.28f;
    [SerializeField] private float passWindupTime = 0.5f;
    [SerializeField] private float leapTime = 0.3f;
    [SerializeField] private float signalTime = 0.15f;
    [SerializeField] private float recoverTime = 1f;
    [SerializeField] private float walkTime = 1.6f;

    [Header("Arena")]
    [SerializeField] private float leftEdge;
    [SerializeField] private float rightEdge;
    [SerializeField] private ColdFlame flamePrefab;
    [SerializeField] private EchoBody visual;

    [Header("Setelah kalah")]
    [SerializeField] private float kneelTime = 2.2f;
    [SerializeField] private float pointTime = 3.5f;
    [SerializeField] private float fadeTime = 1.5f;

    private static readonly State[] Pattern = { State.StrikeWindup, State.DashWindup, State.StrikeWindup, State.PassWindup };

    private State state;
    private float stateDuration = 1f;
    private int step;
    private int extraStrikes;
    private float direction = 1f;
    private float speed;
    private float defeatTime;
    private bool wasAlreadyDefeated;

    public TextId Title => TextId.FirstTaper;
    public bool IsFighting => state != State.Waiting && !IsDefeated;
    public float Remaining => (float)Health / MaxHealth;

    // Sudah selesai menunjuk jalan.
    public bool IsGone => IsDefeated && defeatTime >= kneelTime + pointTime;

    public override string Pose
    {
        get
        {
            if (IsDefeated) return defeatTime < kneelTime ? "kneel" : "point";
            switch (state)
            {
                case State.Walk: return "walk";
                case State.StrikeWindup: return "strike_windup";
                case State.Strike: return "strike";
                case State.DashWindup: return "dash_windup";
                case State.Dash: return "dash";
                case State.PassWindup: return "pass";
                case State.Leap: return "dash";
                case State.Recover: return "recover";
                default: return "idle";
            }
        }
    }

    public override float PoseProgress
    {
        get
        {
            bool isTimed = !IsDefeated && state != State.Waiting && state != State.Walk && state != State.Recover;
            return isTimed ? Mathf.Clamp01(1f - stateTimer / stateDuration) : -1f;
        }
    }

    public override bool PlaysDeath => false;
    public override bool IsAttacking => state == State.Strike || state == State.Dash;
    protected override bool CanBeKnockedBack => false;
    protected override bool StaysDefeated => true;
    private bool IsWindup => state == State.StrikeWindup || state == State.DashWindup || state == State.PassWindup;
    private bool IsHalf => Health * 2 <= MaxHealth;

    protected override Color PoseTint
    {
        get
        {
            if (IsDefeated) return Color.clear;
            if (state == State.PassWindup) return Color.clear; // apinya sendiri yang memberi aba-aba
            if (IsWindup) return Danger(stateTimer <= signalTime ? 0.75f : 0.3f * PoseProgress);
            if (IsAttacking) return Danger(0.45f);
            return state == State.Recover ? Open : Color.clear;
        }
    }

    protected override void Think()
    {
        float toTarget = TargetPosition.x - body.position.x;
        bool isClose = Mathf.Abs(toTarget) <= strikeRange;

        switch (state)
        {
            case State.Waiting:
                Move(0f);
                Face(toTarget);
                if (Mathf.Abs(toTarget) <= wakeRange && Mathf.Abs(TargetPosition.y - body.position.y) < 4f) Enter(State.Walk, walkTime);
                break;

            case State.Walk:
                Face(toTarget);
                Move(isClose ? 0f : Mathf.Sign(toTarget) * walkSpeed);
                bool wantsClose = Pattern[step] == State.StrikeWindup;
                if (stateTimer <= 0f || (isClose && wantsClose) || (!wantsClose && stateTimer < walkTime - 0.3f)) BeginAttack();
                break;

            case State.StrikeWindup:
                Move(0f);
                if (stateTimer > signalTime) Face(toTarget); // arahnya terkunci bersama tanda putihnya
                if (stateTimer <= 0f) Lunge(State.Strike, strikeStep, strikeTime);
                break;

            case State.Strike:
                Move(speed);
                HitPlayerInArea((Vector2)BodyBounds.center + Vector2.right * (Facing * slashSize.x * 0.4f), slashSize, Facing);
                if (stateTimer <= 0f) AfterStrike();
                break;

            case State.DashWindup:
                Move(0f);
                if (stateTimer > signalTime) Face(toTarget);
                if (stateTimer <= 0f) Lunge(State.Dash, dashLength, dashTime);
                break;

            case State.Dash:
                Move(speed);
                HitPlayer(Facing);
                if (stateTimer <= 0f) Enter(State.Recover, recoverTime);
                break;

            case State.PassWindup:
                Move(0f);
                if (stateTimer <= 0f) LeaveFlame(toTarget);
                break;

            case State.Leap:
                Move(speed);
                if (stateTimer <= 0f) Enter(State.Recover, recoverTime * 0.6f);
                break;

            case State.Recover:
                Move(0f);
                if (stateTimer <= 0f) Enter(State.Walk, walkTime);
                break;
        }
    }

    private void BeginAttack()
    {
        State next = Pattern[step];
        step = (step + 1) % Pattern.Length;
        extraStrikes = IsHalf ? 1 : 0;
        AnnounceTelegraph();
        Enter(next, next == State.StrikeWindup ? strikeWindupTime : next == State.DashWindup ? dashWindupTime : passWindupTime);
    }

    private void Lunge(State next, float length, float duration)
    {
        speed = Facing * length / duration;
        AnnounceAttack();
        Enter(next, duration);
    }

    // Di paruh kedua tebasannya menjadi dua, dengan aba-aba yang sama.
    private void AfterStrike()
    {
        if (extraStrikes-- > 0)
        {
            AnnounceTelegraph();
            Enter(State.StrikeWindup, strikeWindupTime);
            return;
        }

        Enter(State.Recover, recoverTime);
    }

    private void LeaveFlame(float toTarget)
    {
        ColdFlame flame = Instantiate(flamePrefab, new Vector3(body.position.x, BodyBounds.min.y, 0f), Quaternion.identity);
        flame.Begin(target, playerLayer);

        // Melompat menembus pemain, ke sisi yang masih luas.
        direction = Mathf.Sign(toTarget);
        float landing = body.position.x + direction * leapLength;
        if (landing < leftEdge || landing > rightEdge) direction = -direction;
        Facing = direction;
        speed = direction * leapLength / leapTime;
        Enter(State.Leap, leapTime);
    }

    protected override bool Threatens(Bounds player, float seconds)
    {
        bool isStrike = state == State.Strike || state == State.StrikeWindup;
        bool isDash = state == State.Dash || state == State.DashWindup;
        if (!isStrike && !isDash) return false;
        if (IsWindup && stateTimer > seconds) return false;

        float left = IsWindup ? seconds - stateTimer : Mathf.Min(seconds, stateTimer);
        float pace = isStrike ? strikeStep / strikeTime : dashLength / dashTime;
        Bounds area = BodyBounds;
        if (isStrike) area = new Bounds(BodyBounds.center + Vector3.right * (Facing * slashSize.x * 0.4f), slashSize);
        return Sweeps(area, Vector2.right * (Facing * pace * left), player);
    }

    private void Move(float velocity)
    {
        float next = body.position.x + velocity * Time.fixedDeltaTime;
        if (next < leftEdge || next > rightEdge) velocity = 0f;
        body.linearVelocity = new Vector2(velocity, body.linearVelocity.y);
    }

    private void Face(float toTarget)
    {
        if (Mathf.Abs(toTarget) > 0.3f) Facing = Mathf.Sign(toTarget);
    }

    private void Enter(State next, float duration)
    {
        state = next;
        stateTimer = duration;
        stateDuration = duration;
    }

    // Burst menghentikan ancang-ancangnya.
    protected override void OnBurst()
    {
        if (IsWindup) Enter(State.Recover, recoverTime);
    }

    protected override void OnRevive()
    {
        step = 0;
        Enter(State.Waiting, 0f);
    }

    protected override void OnDefeated()
    {
        // Dari simpanan: ia sudah tidak ada.
        wasAlreadyDefeated = Time.timeSinceLevelLoad < 0.5f;
        if (wasAlreadyDefeated) defeatTime = kneelTime + pointTime + fadeTime;
        Face(TargetPosition.x - transform.position.x);
    }

    private void LateUpdate()
    {
        if (!IsDefeated) return;

        defeatTime += Time.deltaTime;
        visual.Fade = 1f - Mathf.Clamp01((defeatTime - kneelTime - pointTime) / fadeTime);
    }
}
