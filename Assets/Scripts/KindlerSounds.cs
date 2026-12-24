using UnityEngine;

// Dipasang di Kindler. Menerjemahkan kejadian Kindler menjadi suara.
[RequireComponent(typeof(KindlerMovement), typeof(KindlerStrike), typeof(KindlerHealth))]
public class KindlerSounds : MonoBehaviour
{
    [Header("Gerak")]
    [SerializeField] private Sound jump;
    [SerializeField] private Sound land;
    [SerializeField] private Sound dash;

    [Header("Serangan")]
    // Satu suara untuk setiap tebasan dalam rangkaian. Yang terakhir paling berat.
    [SerializeField] private Sound[] strikes;
    [SerializeField] private Sound strikeHit;
    [SerializeField] private Sound finisherHit;
    [SerializeField] private Sound burst;

    [Header("Gerakan lanjutan")]
    [SerializeField] private Sound charged;
    [SerializeField] private Sound plungeStart;
    [SerializeField] private Sound plungeHit;
    [SerializeField] private Sound emberHop;
    [SerializeField] private Sound chainBurst;
    [SerializeField] private Sound flashDash;

    [Header("Kemampuan")]
    [SerializeField] private Sound emberThrow;
    [SerializeField] private Sound emberLand;
    [SerializeField] private Sound wildfire;
    [SerializeField] private Sound skillFailed;
    [SerializeField] private Sound pass;
    [SerializeField] private Sound perfectPass;

    [Header("Nyawa")]
    [SerializeField] private Sound hurt;
    [SerializeField] private Sound death;
    [SerializeField] private Sound form;
    [SerializeField] private Sound rest;

    private KindlerMovement movement;
    private KindlerStrike striker;
    private KindlerHealth health;
    private Ignition ignition;
    private KindlerPlunge plunge;
    private KindlerSkills skills;
    private KindlerPass passer;

    private void Awake()
    {
        movement = GetComponent<KindlerMovement>();
        striker = GetComponent<KindlerStrike>();
        health = GetComponent<KindlerHealth>();
        ignition = GetComponent<Ignition>();
        plunge = GetComponent<KindlerPlunge>();
        skills = GetComponent<KindlerSkills>();
        passer = GetComponent<KindlerPass>();
    }

    private void OnEnable()
    {
        movement.Jumped += OnJumped;
        movement.Landed += OnLanded;
        movement.Dashed += OnDashed;
        striker.Struck += OnStruck;
        striker.Hit += OnHit;
        striker.Charged += OnCharged;
        plunge.Started += OnPlunged;
        plunge.Bounced += OnBounced;
        plunge.EmberHopped += OnEmberHopped;
        ignition.ChainExploded += OnChainExploded;
        movement.FlashDashed += OnFlashDashed;
        skills.Used += OnSkillUsed;
        skills.Failed += OnSkillFailed;
        skills.EmberLanded += OnEmberLanded;
        passer.Passed += OnPassed;
        health.Hurt += OnHurt;
        health.Died += OnDied;
        health.Respawned += OnRespawned;
        health.Rested += OnRested;
    }

    private void OnDisable()
    {
        movement.Jumped -= OnJumped;
        movement.Landed -= OnLanded;
        movement.Dashed -= OnDashed;
        striker.Struck -= OnStruck;
        striker.Hit -= OnHit;
        striker.Charged -= OnCharged;
        plunge.Started -= OnPlunged;
        plunge.Bounced -= OnBounced;
        plunge.EmberHopped -= OnEmberHopped;
        ignition.ChainExploded -= OnChainExploded;
        movement.FlashDashed -= OnFlashDashed;
        skills.Used -= OnSkillUsed;
        skills.Failed -= OnSkillFailed;
        skills.EmberLanded -= OnEmberLanded;
        passer.Passed -= OnPassed;
        health.Hurt -= OnHurt;
        health.Died -= OnDied;
        health.Respawned -= OnRespawned;
        health.Rested -= OnRested;
    }

    private void OnJumped() => AudioManager.Play(jump);
    private void OnLanded() => AudioManager.Play(land);
    private void OnDashed() => AudioManager.Play(dash);
    private void OnStruck(bool hitSomething) => AudioManager.Play(strikes[striker.ComboStep]);

    private void OnHit(Vector2 position, bool isBurst)
    {
        bool isFinisher = striker.ComboStep == KindlerStrike.ComboLength - 1;
        AudioManager.Play(isBurst ? burst : isFinisher ? finisherHit : strikeHit);
    }

    private void OnCharged() => AudioManager.Play(charged);
    private void OnPlunged() => AudioManager.Play(plungeStart);
    private void OnBounced(Vector2 position) => AudioManager.Play(plungeHit);
    private void OnEmberHopped(Vector2 position) => AudioManager.Play(emberHop);
    private void OnChainExploded(Vector2 position) => AudioManager.Play(chainBurst);
    private void OnFlashDashed() => AudioManager.Play(flashDash);

    private void OnSkillUsed(Skill skill) => AudioManager.Play(skill == Skill.EmberThrow ? emberThrow : wildfire);
    private void OnSkillFailed(Skill skill) => AudioManager.Play(skillFailed);
    private void OnEmberLanded() => AudioManager.Play(emberLand);

    private void OnPassed(Vector2 from, bool isPerfect) => AudioManager.Play(isPerfect ? perfectPass : pass);

    private void OnHurt() => AudioManager.Play(hurt);
    private void OnDied() => AudioManager.Play(death);
    private void OnRespawned() => AudioManager.Play(form);
    private void OnRested() => AudioManager.Play(rest);
}
