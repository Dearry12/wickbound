using System.Collections.Generic;
using UnityEngine;

// Titik menyala yang bisa ditangkap Wickline: pelita gantung, atau sumbu ledak.
// Bara dan musuh ringan juga bisa, tetapi dicari lewat daftar mereka sendiri.
public class WickAnchor : MonoBehaviour
{
    private static readonly List<WickAnchor> all = new List<WickAnchor>();

    [SerializeField] private Lamp lamp; // boleh kosong: selalu menyala

    public static IReadOnlyList<WickAnchor> All => all;

    // Padam berarti tidak bisa dipegang.
    public bool IsLit => (lamp == null || lamp.IsLit) && !IsOut;

    // Diatur oleh benda yang bisa dinyalakan dan dipadamkan.
    public bool IsOut { get; set; }

    private void OnEnable() => all.Add(this);
    private void OnDisable() => all.Remove(this);
}
