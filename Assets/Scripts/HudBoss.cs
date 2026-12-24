using UnityEngine;

// Nama dan sisa kekuatan The Snuffer. Hanya terlihat selama pertarungan.
public class HudBoss : MonoBehaviour
{
    [SerializeField] private Snuffer boss;
    [SerializeField] private HudBar bar;

    // Anak dari objek ini. Script ini harus tetap aktif supaya bisa memunculkannya lagi.
    [SerializeField] private GameObject panel;

    private void Update()
    {
        panel.SetActive(boss.IsFighting);
        if (boss.IsFighting) bar.Show(boss.Remaining);
    }
}
