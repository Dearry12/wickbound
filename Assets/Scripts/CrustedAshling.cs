using UnityEngine;

// Ashling berkerak jelaga. Strike biasa memantul sampai keraknya pecah oleh Burst,
// Plunge Strike, atau Heavy Strike. Setelah itu ia Ashling biasa.
public class CrustedAshling : Ashling
{
    [Header("Kerak")]
    [SerializeField] private GameObject crust; // gambar kerak, menempel di badannya
    [SerializeField] private float staggerTime = 0.6f;

    public bool HasCrust { get; private set; } = true;

    protected override bool CanBeHurtBy(bool isBurst, HitKind kind) => !HasCrust;

    protected override bool TryBreakArmor(bool isBurst, HitKind kind)
    {
        if (!HasCrust || (!isBurst && kind == HitKind.Strike)) return false;

        SetCrust(false);
        Stagger(staggerTime);
        EffectPlayer.Play("crust_break", transform.position);
        return true;
    }

    protected override void OnRevive()
    {
        base.OnRevive();
        SetCrust(true);
    }

    private void SetCrust(bool hasCrust)
    {
        HasCrust = hasCrust;
        crust.SetActive(hasCrust);
    }
}
