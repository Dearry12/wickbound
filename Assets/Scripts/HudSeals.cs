using UnityEngine;
using UnityEngine.UI;

// Menampilkan Wax Seals: satu gambar segel untuk setiap nyawa.
public class HudSeals : MonoBehaviour
{
    [SerializeField] private KindlerHealth target;
    [SerializeField] private Image[] seals;
    [SerializeField] private Sprite wholeSeal;
    [SerializeField] private Sprite crackedSeal;
    [SerializeField] private Sprite emptySeal;

    // Segel yang baru hilang terlihat retak sesaat, supaya pemain sadar mana yang hilang.
    [SerializeField] private float crackTime = 0.5f;

    private int lastSeals;
    private float crackTimer;

    private void Update()
    {
        if (target.Seals < lastSeals) crackTimer = crackTime;
        lastSeals = target.Seals;
        crackTimer -= Time.deltaTime;

        for (int i = 0; i < seals.Length; i++)
        {
            seals[i].enabled = i < target.MaxSeals;
            seals[i].sprite = i < target.Seals ? wholeSeal : JustLost(i) ? crackedSeal : emptySeal;
        }
    }

    private bool JustLost(int index)
    {
        return index == target.Seals && crackTimer > 0f;
    }
}
