using System.Collections.Generic;
using UnityEngine;

// Hal-hal yang diajarkan menara. Disimpan memakai namanya, jadi jangan mengganti nama yang sudah ada.
public enum Lesson
{
    Move, Jump, Dash, Strike, EmberBurst, Rest, BreakKnot, EmberThrow, UpStrike, ReturnCinder,
    PlungeStrike, HeavyStrike, Wildfire, FlashDash, LightsOut, LightLamps, PassFlame, Melt, Wickline, FuseRide,
    SendLight, LowFlame, HoldDark, VoiceHigher, VoiceQuick, ComeHome
}

// Mencatat gerakan yang sudah pernah dilakukan pemain, dengan sengaja ataupun tidak.
// Yang sudah tercatat tidak pernah diajarkan lagi, juga setelah permainan dibuka ulang.
public class LessonLog : MonoBehaviour
{
    [SerializeField] private KindlerMovement player;
    [SerializeField] private Enemy firstEnemy; // boleh kosong: Burst langsung boleh diajarkan
    [SerializeField] private Enemy firstTaper; // boleh kosong
    [SerializeField] private SootKnot knot;
    [SerializeField] private Snuffer snuffer;
    [SerializeField] private Lamp[] lamps;
    [SerializeField] private PowerMoment moment;

    // Ledakan yang tidak disengaja sebelum tempat latihannya belum dihitung bisa, supaya tetap dijelaskan di sana.
    [SerializeField] private float burstTaughtFromX;

    [Header("Bantuan yang menunggu")]
    [SerializeField] private int hitsBeforeFlashHint = 3;
    [SerializeField] private float lampHintDelay = 12f;

    private readonly HashSet<Lesson> done = new HashSet<Lesson>();
    private KindlerStrike strike;
    private KindlerPlunge plunge;
    private KindlerSkills skills;
    private KindlerHealth health;
    private Ignition ignition;
    private KindlerWeapons weapons;
    private KindlerMelt melt;
    private KindlerWickline wickline;
    private KindlerFuse fuse;
    private KindlerWick wick;
    private bool wasLow; // api hampir padam sejak pukulan terakhir
    private bool firstEnemyFell;
    private int hitsTaken;
    private float darkTime;

    private void Awake()
    {
        strike = player.GetComponent<KindlerStrike>();
        plunge = player.GetComponent<KindlerPlunge>();
        skills = player.GetComponent<KindlerSkills>();
        health = player.GetComponent<KindlerHealth>();
        ignition = player.GetComponent<Ignition>();
        weapons = player.GetComponent<KindlerWeapons>();
        melt = player.GetComponent<KindlerMelt>();
        wickline = player.GetComponent<KindlerWickline>();
        fuse = player.GetComponent<KindlerFuse>();
        wick = player.GetComponent<KindlerWick>();
    }

    private void Start()
    {
        if (GameSave.IsTracking)
        {
            foreach (Lesson lesson in System.Enum.GetValues(typeof(Lesson)))
            {
                if (GameSave.Data.lessons.Contains(lesson.ToString())) done.Add(lesson);
            }
        }

        player.Jumped += OnJumped;
        player.Dashed += OnDashed;
        player.FlashDashed += OnFlashDashed;
        strike.Struck += OnStruck;
        plunge.Started += OnPlunged;
        ignition.Exploded += OnExploded;
        skills.Used += OnSkillUsed;
        health.Hurt += OnHurt;
        health.Rested += OnRested;
        weapons.Passed += OnPassed;
        melt.Started += OnMelted;
        wickline.Thrown += OnLineThrown;
        fuse.Started += OnFuseStarted;
        knot.Broken += OnKnotBroken;
        if (firstEnemy != null) firstEnemy.Defeated += OnFirstEnemyFell;
        CinderBlob.Returned += OnCinderReturned;
        foreach (Lamp lamp in lamps) lamp.Lit += OnLampLit;
    }

    private void OnDestroy()
    {
        player.Jumped -= OnJumped;
        player.Dashed -= OnDashed;
        player.FlashDashed -= OnFlashDashed;
        strike.Struck -= OnStruck;
        plunge.Started -= OnPlunged;
        ignition.Exploded -= OnExploded;
        skills.Used -= OnSkillUsed;
        health.Hurt -= OnHurt;
        health.Rested -= OnRested;
        weapons.Passed -= OnPassed;
        melt.Started -= OnMelted;
        wickline.Thrown -= OnLineThrown;
        fuse.Started -= OnFuseStarted;
        knot.Broken -= OnKnotBroken;
        if (firstEnemy != null) firstEnemy.Defeated -= OnFirstEnemyFell;
        CinderBlob.Returned -= OnCinderReturned;
        foreach (Lamp lamp in lamps) lamp.Lit -= OnLampLit;
    }

    private void Update()
    {
        if (Mathf.Abs(player.Velocity.x) > 1f) Finish(Lesson.Move);
        wasLow = wick.Model.State == WickState.Fading;
        darkTime = snuffer.IsDark ? darkTime + Time.deltaTime : 0f;
    }

    public bool IsDone(Lesson lesson) => done.Contains(lesson);

    // Apakah hal ini sudah ada gunanya diajarkan sekarang?
    public bool IsReady(Lesson lesson)
    {
        switch (lesson)
        {
            case Lesson.EmberBurst: return firstEnemy == null || firstEnemyFell;
            case Lesson.EmberThrow: return skills.Has(Skill.EmberThrow);
            case Lesson.Wildfire: return skills.Has(Skill.Wildfire);
            case Lesson.PassFlame: return weapons.Owned.Count > 1;
            case Lesson.FlashDash: return hitsTaken >= hitsBeforeFlashHint;
            case Lesson.LightsOut: return snuffer.IsDark;
            case Lesson.LowFlame: return wick.Model.State == WickState.Fading;
            case Lesson.VoiceQuick: return firstTaper != null && firstTaper.IsDefeated;
            case Lesson.ComeHome: return snuffer.IsDefeated;
            case Lesson.LightLamps: return darkTime >= lampHintDelay;
            default: return true;
        }
    }

    public void Finish(Lesson lesson)
    {
        if (!done.Add(lesson) || !GameSave.IsTracking) return;

        GameSave.Data.lessons.Add(lesson.ToString());
        GameSave.Write();
    }

    private void OnJumped() => Finish(Lesson.Jump);
    private void OnDashed() => Finish(Lesson.Dash);
    private void OnPlunged() => Finish(Lesson.PlungeStrike);
    private void OnHurt() => hitsTaken++;
    private void OnMelted() => Finish(Lesson.Melt);
    private void OnLineThrown() => Finish(Lesson.Wickline);
    private void OnFuseStarted() => Finish(Lesson.FuseRide);
    private void OnPassed() => Finish(Lesson.PassFlame);
    private void OnRested() => Finish(Lesson.Rest);
    private void OnKnotBroken() => Finish(Lesson.BreakKnot);
    private void OnFirstEnemyFell() => firstEnemyFell = true;
    private void OnCinderReturned() => Finish(Lesson.ReturnCinder);
    private void OnLampLit() => Finish(Lesson.LightLamps);
    private void OnSkillUsed(Skill skill) => Finish(skill == Skill.EmberThrow ? Lesson.EmberThrow : Lesson.Wildfire);

    private void OnExploded(Vector2 position, bool isHot)
    {
        if (position.x >= burstTaughtFromX) Finish(Lesson.EmberBurst);
    }

    private void OnStruck(bool hitSomething)
    {
        if (hitSomething && wasLow) Finish(Lesson.LowFlame);
        Finish(strike.IsHeavy ? Lesson.HeavyStrike : strike.IsUpward ? Lesson.UpStrike : Lesson.Strike);
    }

    // Keberhasilan pertama biasanya tidak disengaja, jadi saat itulah namanya diperkenalkan.
    private void OnFlashDashed()
    {
        if (!IsDone(Lesson.FlashDash)) moment.ShowName(TextId.FlashDash, TextId.StoryFlashDash);
        Finish(Lesson.FlashDash);
    }
}
