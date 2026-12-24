using UnityEngine;

// Dipasang di objek Progress di scene permainan. Mengembalikan dunia sesuai simpanan,
// lalu menyimpan lagi setiap ada kemajuan.
// Berjalan lebih awal supaya kamera langsung mulai di posisi Kindler yang benar.
[DefaultExecutionOrder(-50)]
public class GameProgress : MonoBehaviour
{
    [SerializeField] private KindlerHealth player;
    [SerializeField] private Enemy boss;
    [SerializeField] private SootKnot[] knots;
    [SerializeField] private RestBrazier[] braziers;

    private KindlerWeapons weapons;

    // Start, bukan Awake: semua objek dunia sudah siap.
    private void Start()
    {
        if (!GameSave.IsTracking) return;

        weapons = player.GetComponent<KindlerWeapons>();

        Restore();

        // Mendengarkan setelah Restore, supaya pemulihan tidak dianggap kemajuan baru.
        player.Rested += OnRested;
        boss.Defeated += Save;
        weapons.Changed += Save;
        foreach (SootKnot knot in knots) knot.Broken += Save;
    }

    private void OnDestroy()
    {
        if (weapons == null) return; // tidak pernah mendengarkan

        player.Rested -= OnRested;
        weapons.Changed -= Save;
        boss.Defeated -= Save;
        foreach (SootKnot knot in knots) knot.Broken -= Save;
    }

    private void Restore()
    {
        SaveData data = GameSave.Data;
        if (!data.hasProgress) return;

        foreach (SootKnot knot in knots)
        {
            if (data.brokenKnots.Contains(knot.name)) knot.RestoreBroken();
        }

        foreach (RestBrazier brazier in braziers)
        {
            if (data.litBraziers.Contains(brazier.name)) brazier.RestoreLit();
        }

        weapons.Restore(data.weapons, data.weapon);
        if (data.bossDefeated) boss.RestoreDefeated();

        // Belum pernah beristirahat: tetap mulai dari awal level.
        if (data.litBraziers.Count > 0) player.StartAt(data.checkpoint);
    }

    private void OnRested()
    {
        GameSave.Data.checkpoint = player.transform.position;
        Save();
    }

    private void Save()
    {
        SaveData data = GameSave.Data;
        data.hasProgress = true;
        data.bossDefeated = boss.IsDefeated;

        data.weapon = weapons.Current.kind.ToString();
        data.weapons.Clear();
        foreach (WeaponData owned in weapons.Owned) data.weapons.Add(owned.kind.ToString());

        data.brokenKnots.Clear();
        foreach (SootKnot knot in knots)
        {
            if (knot.IsBroken) data.brokenKnots.Add(knot.name);
        }

        data.litBraziers.Clear();
        foreach (RestBrazier brazier in braziers)
        {
            if (brazier.IsLit) data.litBraziers.Add(brazier.name);
        }

        GameSave.Write();
    }
}
