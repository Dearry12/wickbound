using UnityEngine;

// Dipasang di objek Audio. Suara benda dunia: Soot Knot yang pecah dan tungku yang menyala.
public class WorldSounds : MonoBehaviour
{
    [SerializeField] private SootKnot[] knots;
    [SerializeField] private Furnace furnace;
    [SerializeField] private Sound knotHit;
    [SerializeField] private Sound knotBroken;
    [SerializeField] private Sound furnaceLit;

    private void OnEnable()
    {
        foreach (SootKnot knot in knots)
        {
            knot.Resisted += OnKnotHit;
            knot.Broken += OnKnotBroken;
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

        furnace.Lit -= OnFurnaceLit;
    }

    private void OnKnotHit() => AudioManager.Play(knotHit);
    private void OnKnotBroken() => AudioManager.Play(knotBroken);
    private void OnFurnaceLit() => AudioManager.Play(furnaceLit);
}
