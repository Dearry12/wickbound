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

    [Header("Nyawa")]
    [SerializeField] private Sound hurt;
    [SerializeField] private Sound death;
    [SerializeField] private Sound form;
    [SerializeField] private Sound rest;

    private KindlerMovement movement;
    private KindlerStrike striker;
    private KindlerHealth health;

    private void Awake()
    {
        movement = GetComponent<KindlerMovement>();
        striker = GetComponent<KindlerStrike>();
        health = GetComponent<KindlerHealth>();
    }

    private void OnEnable()
    {
        movement.Jumped += OnJumped;
        movement.Landed += OnLanded;
        movement.Dashed += OnDashed;
        striker.Struck += OnStruck;
        striker.Hit += OnHit;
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

    private void OnHurt() => AudioManager.Play(hurt);
    private void OnDied() => AudioManager.Play(death);
    private void OnRespawned() => AudioManager.Play(form);
    private void OnRested() => AudioManager.Play(rest);
}
