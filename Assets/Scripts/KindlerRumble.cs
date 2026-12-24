using UnityEngine;

// Menerjemahkan kejadian pertarungan menjadi getaran controller. Hanya mendengarkan.
public class KindlerRumble : MonoBehaviour
{
    [SerializeField] private KindlerStrike strike;
    [SerializeField] private Ignition ignition;
    [SerializeField] private KindlerSkills skills;
    [SerializeField] private KindlerHealth health;
    [SerializeField] private Snuffer snuffer;

    [Header("Kekuatan")]
    [SerializeField] private Rumble strikeHit = new Rumble { light = 0.3f, duration = 0.07f };
    [SerializeField] private Rumble heavyOrBurst = new Rumble { heavy = 0.35f, light = 0.5f, duration = 0.15f };
    [SerializeField] private Rumble hurt = new Rumble { heavy = 0.8f, light = 0.6f, duration = 0.25f };
    [SerializeField] private Rumble slam = new Rumble { heavy = 1f, light = 0.5f, duration = 0.3f };

    private void OnEnable()
    {
        strike.Hit += OnStrikeHit;
        ignition.Exploded += OnExploded;
        skills.Used += OnSkillUsed;
        health.Hurt += OnHurt;
        if (snuffer != null) snuffer.Slammed += OnSlammed;
    }

    private void OnDisable()
    {
        strike.Hit -= OnStrikeHit;
        ignition.Exploded -= OnExploded;
        skills.Used -= OnSkillUsed;
        health.Hurt -= OnHurt;
        if (snuffer != null) snuffer.Slammed -= OnSlammed;
        GamepadRumble.Stop();
    }

    private void OnStrikeHit(Vector2 position, bool isBurst) => GamepadRumble.Play(strike.IsHeavy ? heavyOrBurst : strikeHit);
    private void OnExploded(Vector2 position, bool isHot) => GamepadRumble.Play(heavyOrBurst);
    private void OnHurt() => GamepadRumble.Play(hurt);
    private void OnSlammed() => GamepadRumble.Play(slam);

    private void OnSkillUsed(Skill skill)
    {
        if (skill == Skill.Wildfire) GamepadRumble.Play(heavyOrBurst);
    }
}
