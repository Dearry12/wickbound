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
    [SerializeField] private RestBrazier[] braziers; // urut dari bawah menara
    [SerializeField] private Enemy firstTaper;       // boleh kosong
    [SerializeField] private WarmEffigy[] effigies = new WarmEffigy[0];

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
        foreach (WarmEffigy effigy in effigies) effigy.Warmed += Save;
        if (firstTaper != null) firstTaper.Defeated += Save;
    }

    private void OnDestroy()
    {
        if (weapons == null) return; // tidak pernah mendengarkan

        player.Rested -= OnRested;
        weapons.Changed -= Save;
        boss.Defeated -= Save;
        foreach (SootKnot knot in knots) knot.Broken -= Save;
        foreach (WarmEffigy effigy in effigies) effigy.Warmed -= Save;
        if (firstTaper != null) firstTaper.Defeated -= Save;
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
        if (data.taperDefeated && firstTaper != null) firstTaper.RestoreDefeated();

        foreach (WarmEffigy effigy in effigies)
        {
            if (data.warmEffigies.Contains(effigy.name)) effigy.Restore();
        }

        // Belum pernah beristirahat: tetap mulai dari awal level.
        if (data.litBraziers.Count == 0) return;
        if (data.hasOldCheckpoint) data.checkpoint = LastLitPlace();
        player.StartAt(data.checkpoint);
    }

    // Tungku tertinggi yang sudah menyala.
    private Vector2 LastLitPlace()
    {
        Vector2 place = player.transform.position;
        foreach (RestBrazier brazier in braziers)
        {
            if (brazier.IsLit) place = brazier.transform.position;
        }

        return place;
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
        data.taperDefeated = firstTaper != null && firstTaper.IsDefeated;

        data.warmEffigies.Clear();
        foreach (WarmEffigy effigy in effigies)
        {
            if (effigy.IsWarm) data.warmEffigies.Add(effigy.name);
        }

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
