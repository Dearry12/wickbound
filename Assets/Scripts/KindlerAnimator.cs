using UnityEngine;

public enum KindlerPose { Idle, Walk, Run, Jump, Fall, Dash, Strike, Hurt, Form, Death }

// Dipasang di KindlerVisual. Memilih animasi badan dari keadaan Kindler.
// Hanya membaca: hitbox, kerusakan, dan gerak tetap ditentukan script lain.
[RequireComponent(typeof(Animator))]
public class KindlerAnimator : MonoBehaviour
{
    private const float MovingSpeed = 0.1f;

    [SerializeField] private float walkBelowSpeed = 4f;

    // Sama dengan panjang clip-nya, supaya pose tidak terpotong.
    [Header("Durasi pose sekali main (detik)")]
    [SerializeField] private float strikeTime = 0.25f;
    [SerializeField] private float hurtTime = 0.16f;
    [SerializeField] private float formTime = 0.48f;
    [SerializeField] private float landTime = 0.14f;

    [Header("Rangkaian Strike")]
    [SerializeField] private float strikeWindup = 0.03f;

    [Header("Pose yang ditahan")]
    [SerializeField] private float chargePoseDelay = 0.2f; // ketukan biasa tidak pernah sampai ke sini
    [SerializeField] private float plantTime = 0.12f;
    [SerializeField] private float plungeFrame = 0.1f;     // detik ke berapa di tebasan ketiga

    private Animator animator;
    private KindlerMovement movement;
    private KindlerHealth health;
    private KindlerStrike strike;
    private KindlerSkills skills;
    private KindlerPass passer;
    private KindlerWickline wickline;
    private float poseTimer;
    private bool wasAirborne;
    private bool isLanding;
    private KindlerWeapons weapons;
    private float swingTime; // panjang ayunan yang sedang diputar, 0 kalau tidak ada

    // Dibaca kepala, mata, api, dan syal.
    public KindlerPose Pose { get; private set; } = KindlerPose.Idle;

    // 0 mulai mengayun, 1 selesai, -1 tidak sedang mengayun. Dibaca KindlerRig untuk gerak senjatanya.
    public float SwingProgress => swingTime > 0f && poseTimer > 0f ? 1f - poseTimer / swingTime : -1f;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        movement = GetComponentInParent<KindlerMovement>();
        health = GetComponentInParent<KindlerHealth>();
        strike = GetComponentInParent<KindlerStrike>();
        skills = GetComponentInParent<KindlerSkills>();
        passer = GetComponentInParent<KindlerPass>();
        wickline = GetComponentInParent<KindlerWickline>();
        weapons = GetComponentInParent<KindlerWeapons>();
    }

    private void OnEnable()
    {
        health.Hurt += OnHurt;
        health.Died += OnDied;
        health.Respawned += OnRespawned;
        strike.Struck += OnStruck;
        skills.Used += OnSkillUsed;
        passer.Passed += OnPassed;
    }

    private void OnDisable()
    {
        health.Hurt -= OnHurt;
        health.Died -= OnDied;
        health.Respawned -= OnRespawned;
        strike.Struck -= OnStruck;
        skills.Used -= OnSkillUsed;
        passer.Passed -= OnPassed;
    }

    private void Update()
    {
        if (health.IsDying) return; // Death bertahan sampai Kindler terbentuk lagi.

        poseTimer -= Time.deltaTime;

        if (movement.IsPlunging)
        {
            HoldStrike(plungeFrame);
            return;
        }

        if (strike.ChargeTime > chargePoseDelay && Pose != KindlerPose.Hurt)
        {
            HoldStrike(0f);
            return;
        }

        if (poseTimer > 0f && !IsInterrupted()) return;

        poseTimer = 0f;
        KindlerPose next = ChoosePose();
        bool justLanded = wasAirborne && movement.IsGrounded;
        wasAirborne = !movement.IsGrounded;

        // Mendarat lalu diam: badannya menekuk sebentar. Kalau langsung lari, dilewati.
        if (justLanded && next == KindlerPose.Idle)
        {
            Play(KindlerPose.Idle, "Kindler_Land");
            poseTimer = landTime;
            isLanding = true;
            return;
        }

        if (next != Pose || isLanding) Play(next, "Kindler_" + next);
    }

    // Diperiksa dari yang paling penting.
    private KindlerPose ChoosePose()
    {
        Vector2 velocity = movement.Velocity;
        float speed = Mathf.Abs(velocity.x);

        if (movement.IsDashing || wickline.IsPulling) return KindlerPose.Dash;
        if (velocity.y > MovingSpeed) return KindlerPose.Jump;
        if (!movement.IsGrounded) return KindlerPose.Fall;
        if (speed < MovingSpeed) return KindlerPose.Idle;
        return speed < walkBelowSpeed ? KindlerPose.Walk : KindlerPose.Run;
    }

    // Pemain tidak pernah menunggu animasi selesai.
    private bool IsInterrupted()
    {
        if (movement.IsDashing) return true;

        Vector2 velocity = movement.Velocity;
        bool moving = Mathf.Abs(velocity.x) > MovingSpeed || velocity.y > MovingSpeed;
        return (Pose == KindlerPose.Form || isLanding) && moving;
    }

    private void OnStruck(bool hitSomething)
    {
        // Pukulan yang kena langsung mulai dari tebasan. Kalau tidak,
        // hit stop akan membekukan Kindler di pose ancang-ancang.
        float start = hitSomething ? strikeWindup : 0f;
        int slash = strike.IsUpward ? 2 : strike.ComboStep + 1; // tebasan kedua mengayun naik
        Play(KindlerPose.Strike, "Kindler_Strike" + slash, start);

        // Senjata ringan mengayun lebih cepat, yang berat lebih lambat. Pukulannya sendiri tetap kena saat ditekan.
        float length = weapons.Current.swingTime;
        animator.speed = strikeTime / length;
        poseTimer = length * (1f - start / strikeTime);
        swingTime = length;
    }

    // Belum ada pose khusus: melempar memakai tebasan kedua, Wildfire memakai yang ketiga.
    private void OnSkillUsed(Skill skill)
    {
        Play(KindlerPose.Strike, skill == Skill.EmberThrow ? "Kindler_Strike2" : "Kindler_Strike3", strikeWindup);
        poseTimer = strikeTime - strikeWindup;
    }

    // Menancapkan senjata lama: potongan pendek dari tebasan ke bawah. Perfect Pass sudah punya tebasannya sendiri.
    private void OnPassed(Vector2 from, bool isPerfect)
    {
        if (isPerfect || movement.IsDashing || movement.IsPlunging) return;

        Play(KindlerPose.Strike, "Kindler_Strike1", strikeTime - plantTime);
        poseTimer = plantTime;
    }

    // Diputar ulang di titik yang sama setiap frame, jadi terlihat diam.
    private void HoldStrike(float time)
    {
        Play(KindlerPose.Strike, "Kindler_Strike3", time);
        poseTimer = 0f;
    }

    private void OnHurt()
    {
        Play(KindlerPose.Hurt, "Kindler_Hurt");
        poseTimer = hurtTime;
    }

    private void OnDied()
    {
        Play(KindlerPose.Death, "Kindler_Death");
    }

    private void OnRespawned() => PlayForm();

    // Terbentuk dari lilin: setelah kalah, dan di akhir pembuka.
    public void PlayForm()
    {
        Play(KindlerPose.Form, "Kindler_Form");
        poseTimer = formTime;
    }

    private void Play(KindlerPose pose, string stateName, float startTime = 0f)
    {
        Pose = pose;
        isLanding = false;
        swingTime = 0f;
        animator.speed = 1f;
        animator.PlayInFixedTime(stateName, 0, startTime);
    }
}
