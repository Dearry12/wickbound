using System.Collections.Generic;
using UnityEngine;

// Percikan dari Twin Sparks yang ditinggalkan: menunggu sebentar, lalu melompat dan menempel di musuh terdekat.
// Tanpa musuh di dekatnya, ia tetap menjadi bara kecil di tempatnya.
public class HoppingSpark : MonoBehaviour
{
    private const float HopHeight = 1.2f;

    private Ember ember;
    private CombatTuning tuning;
    private List<Enemy> chosen;
    private Enemy goal;
    private Vector2 start;
    private float time;

    public void Begin(Ember newEmber, float delay, CombatTuning newTuning, List<Enemy> alreadyChosen)
    {
        ember = newEmber;
        tuning = newTuning;
        chosen = alreadyChosen;
        start = transform.position;
        time = -delay;
    }

    private void Update()
    {
        time += Time.deltaTime;
        if (time < 0f) return;

        if (goal == null)
        {
            goal = Enemy.FindNearest(start, tuning.sparkReach, chosen);
            time = 0f; // belum ada musuh: melompat begitu ada yang mendekat
            if (goal == null) return;

            chosen.Add(goal);
        }

        if (goal.IsDefeated)
        {
            enabled = false;
            return;
        }

        float progress = Mathf.Clamp01(time / tuning.sparkTime);
        Vector2 arc = Vector2.up * (Mathf.Sin(progress * Mathf.PI) * HopHeight);
        ember.Carry(Vector2.Lerp(start, goal.transform.position, progress) + arc);
        if (progress < 1f) return;

        ember.StickTo(goal);
        enabled = false;
    }
}
