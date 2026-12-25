using UnityEngine;

// Burst beruntun: setiap Burst yang menyusul sebelum waktunya habis lebih kuat dari yang sebelumnya.
// Mulai dari yang ketiga ledakannya putih panas. Dipasang sendiri oleh Ignition.
public class BurstStreak : MonoBehaviour
{
    private CombatTuning tuning;
    private float timer;

    public int Count { get; private set; }

    // 1 baru saja meledak, 0 rangkaiannya habis. Dibaca oleh BurstWords.
    public float Left => Count > 0 ? Mathf.Clamp01(timer / tuning.streakTime) : 0f;

    public int BonusDamage => Mathf.Min(Mathf.Max(Count - 1, 0) * tuning.streakDamage, tuning.streakMaxDamage);
    public bool IsBlazing => Count >= tuning.blazeCount;

    public void Setup(CombatTuning newTuning)
    {
        tuning = newTuning;
    }

    public void Add()
    {
        Count++;
        timer = tuning.streakTime;
    }

    public void Clear()
    {
        Count = 0;
        timer = 0f;
    }

    private void Update()
    {
        if (Count == 0) return;

        timer -= Time.deltaTime;
        if (timer <= 0f) Clear();
    }
}
