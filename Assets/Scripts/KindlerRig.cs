using UnityEngine;

// Dipasang di KindlerVisual. Menempelkan bagian Kindler ke titik anchor frame badan.
// Berjalan sebelum script tampilan lain, karena mereka membaca Current.
[DefaultExecutionOrder(-10)]
public class KindlerRig : MonoBehaviour
{
    [SerializeField] private KindlerAnchorData data;
    [SerializeField] private SpriteRenderer body;  // badan (yang dianimasikan)
    [SerializeField] private Transform head;       // kepala (anak dari badan)

    // Data untuk frame badan yang sedang tampil.
    public BodyAnchor Current { get; private set; }

    // LateUpdate jalan SETELAH Animator mengganti sprite,
    // jadi kita selalu membaca frame yang benar
    private void LateUpdate()
    {
        BodyAnchor anchor = data.FindBody(body.sprite);
        if (anchor == null) return;

        Current = anchor;
        head.localPosition = anchor.head;
    }
}
