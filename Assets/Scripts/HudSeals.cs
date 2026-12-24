using UnityEngine;
using UnityEngine.UI;

// Menampilkan Wax Seals: satu gambar segel untuk setiap nyawa.
public class HudSeals : MonoBehaviour
{
    [SerializeField] private KindlerHealth target;
    [SerializeField] private Image[] seals;
    [SerializeField] private Sprite wholeSeal;
    [SerializeField] private Sprite brokenSeal;

    private void Update()
    {
        for (int i = 0; i < seals.Length; i++)
        {
            seals[i].enabled = i < target.MaxSeals;
            seals[i].sprite = i < target.Seals ? wholeSeal : brokenSeal;
        }
    }
}
