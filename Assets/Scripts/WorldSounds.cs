using UnityEngine;

// Dipasang di objek Audio. Suara benda dunia: Soot Knot, tungku, dan pelita arena.
public class WorldSounds : MonoBehaviour
{
    [SerializeField] private SootKnot[] knots;
    [SerializeField] private Furnace furnace;
    [SerializeField] private Lamp[] lamps = new Lamp[0]; // scene latihan tidak punya pelita
    [SerializeField] private Sound knotHit;
    [SerializeField] private Sound knotBroken;
    [SerializeField] private Sound furnaceLit;
    [SerializeField] private Sound lampLit;
    [SerializeField] private Sound lampOut;

    private void OnEnable()
    {
        foreach (SootKnot knot in knots)
        {
            knot.Resisted += OnKnotHit;
            knot.Broken += OnKnotBroken;
        }

        foreach (Lamp lamp in lamps)
        {
            lamp.Lit += OnLampLit;
            lamp.WentOut += OnLampOut;
        }

        furnace.Lit += OnFurnaceLit;
    }

    private void OnDisable()
    {
        foreach (SootKnot knot in knots)
        {
            knot.Resisted -= OnKnotHit;
            knot.Broken -= OnKnotBroken;
        }

        foreach (Lamp lamp in lamps)
        {
            lamp.Lit -= OnLampLit;
            lamp.WentOut -= OnLampOut;
        }

        furnace.Lit -= OnFurnaceLit;
    }

    private void OnKnotHit() => AudioManager.Play(knotHit);
    private void OnKnotBroken() => AudioManager.Play(knotBroken);
    private void OnFurnaceLit() => AudioManager.Play(furnaceLit);
    private void OnLampLit() => AudioManager.Play(lampLit);
    private void OnLampOut() => AudioManager.Play(lampOut);
}
