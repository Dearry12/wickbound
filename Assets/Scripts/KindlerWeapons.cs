using System;
using System.Collections.Generic;
using UnityEngine;

// Senjata yang sudah ditemukan, dan yang sedang dipegang.
// Berjalan lebih awal, karena script lain membaca Current sejak awal.
[DefaultExecutionOrder(-60)]
public class KindlerWeapons : MonoBehaviour
{
    [SerializeField] private WeaponData[] all; // yang pertama selalu dimiliki

    // Mendapat atau berganti senjata. Didengarkan oleh simpanan.
    public event Action Changed;

    // Berganti di tengah permainan. Tidak langsung disimpan, supaya pertarungan tidak menunggu disk.
    public event Action Passed;

    private readonly List<WeaponData> owned = new List<WeaponData>();

    public WeaponData Current { get; private set; }
    public IReadOnlyList<WeaponData> Owned => owned;

    private void Awake()
    {
        owned.Add(all[0]);
        Current = all[0];
    }

    public bool Has(WeaponKind kind) => owned.Contains(Find(kind));

    // Senjata baru langsung dipegang, supaya bisa dicoba.
    public void Give(WeaponKind kind)
    {
        if (!Has(kind)) owned.Add(Find(kind));
        Equip(kind);
    }

    public void Equip(WeaponKind kind)
    {
        Current = Find(kind);
        Changed?.Invoke();
    }

    public void PassTo(WeaponData weapon)
    {
        Current = weapon;
        Passed?.Invoke();
    }

    // Senjata berikutnya menurut urutan ditemukan.
    public WeaponData Next => owned[(owned.IndexOf(Current) + 1) % owned.Count];

    // Dari simpanan. Nama yang tidak dikenal dilewati.
    public void Restore(List<string> names, string equipped)
    {
        foreach (WeaponData weapon in all)
        {
            string weaponName = weapon.kind.ToString();
            if (names.Contains(weaponName) && !owned.Contains(weapon)) owned.Add(weapon);
            if (weaponName == equipped && owned.Contains(weapon)) Current = weapon;
        }
    }

    private WeaponData Find(WeaponKind kind) => Array.Find(all, weapon => weapon.kind == kind);
}
