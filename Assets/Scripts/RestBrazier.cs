using UnityEngine;
using UnityEngine.Rendering.Universal;

// Tungku istirahat: memulihkan Kindler dan menjadi tempatnya terbentuk lagi.
[RequireComponent(typeof(Light2D))]
public class RestBrazier : MonoBehaviour
{
    [SerializeField] private KindlerHealth target;
    [SerializeField] private float interactRange = 1.8f;
    [SerializeField] private InteractPrompt prompt;

    [Header("Kemampuan yang diajarkan")]
    [SerializeField] private bool teachesSkill;
    [SerializeField] private Skill skill;
    [SerializeField] private KindlerSkills skills;
    [SerializeField] private PowerMoment moment;
    [SerializeField] private PowerIntro intro;
    [SerializeField] private int introLine; // petunjuk tombol di PowerMoment

    [Header("Pilihan senjata")]
    [SerializeField] private WeaponChoice choice; // boleh kosong

    [Header("Cahaya")]
    [SerializeField] private float litRadius = 6f;
    [SerializeField] private float litIntensity = 1f;
    [SerializeField] private float lightUpTime = 0.5f;

    private Light2D fire;
    private bool isLit;
    private float lightTimer;

    // Dibaca oleh simpanan.
    public bool IsLit => isLit;

    private bool PlayerIsNear =>
        target != null && Vector2.Distance(transform.position, target.transform.position) <= interactRange;

    private void Awake()
    {
        fire = GetComponent<Light2D>();
        SetFire(0f);
    }

    private void Update()
    {
        if (isLit && lightTimer < lightUpTime)
        {
            lightTimer += Time.deltaTime;
            SetFire(Mathf.Clamp(lightTimer / lightUpTime, 0f, 1f));
        }

        prompt.Show(PlayerIsNear && !PowerMoment.IsShowing && !KindlerInput.IsWatching);

        if (!PlayerIsNear || !KindlerInput.InteractPressed) return;

        bool isNew = teachesSkill && !skills.Has(skill);
        bool wasLit = isLit;
        isLit = true;
        Teach();
        target.Rest(target.transform.position);
        if (isNew && moment != null) moment.Play(intro, transform.position, introLine);
        else if (wasLit && choice != null) choice.Open();
    }

    // Sudah dinyalakan di permainan sebelumnya. Kemampuannya ikut kembali, jadi simpanan
    // cukup mencatat tungkunya, dan simpanan lama tetap berlaku.
    public void RestoreLit()
    {
        isLit = true;
        Teach();
    }

    private void Teach()
    {
        if (teachesSkill) skills.Unlock(skill);
    }

    private void SetFire(float progress)
    {
        fire.intensity = litIntensity * progress;
        fire.pointLightOuterRadius = litRadius * progress;
    }
}
