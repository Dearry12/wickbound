using UnityEngine;

// Ashling berkerak jelaga. Strike biasa memantul sampai keraknya pecah oleh Burst,
// Plunge Strike, atau Heavy Strike. Setelah itu ia Ashling biasa.
public class CrustedAshling : Ashling
{
    [Header("Kerak")]
    [SerializeField] private float staggerTime = 0.6f;

    public bool HasCrust { get; private set; } = true;

    // Gambar berkeraknya punya nama yang sama dengan awalan "crust_".
    public override string Pose
    {
        get
        {
            string pose = base.Pose;
            if (!HasCrust) return pose;
            return pose == "hurt" ? "crust_idle" : "crust_" + pose;
        }
    }

    public override bool IsLight => false; // keraknya terlalu berat
    public override bool IsOpenToBurst => !IsDefeated; // Burst memecahkan keraknya
    protected override bool CanBeHurtBy(bool isBurst, HitKind kind) => !HasCrust;

    protected override bool TryBreakArmor(bool isBurst, HitKind kind)
    {
        if (!HasCrust || (!isBurst && kind == HitKind.Strike)) return false;

        HasCrust = false;
        Stagger(staggerTime);
        EffectPlayer.Play("ash_crust", transform.position);
        return true;
    }

    protected override void OnRevive()
    {
        base.OnRevive();
        HasCrust = true;
    }
}
