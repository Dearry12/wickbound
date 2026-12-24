using UnityEngine;

// Satu baris data: "kalau badan menampilkan sprite ini, bagian lain ada di sini".
// Semua posisi dalam unit, relatif terhadap KindlerVisual.
[System.Serializable]
public class BodyAnchor
{
    public Sprite sprite;
    public Vector2 head;
    public Vector2 hand;
    public Vector2 offHand;      // tangan satunya, untuk belati kedua
    public bool hasWeaponAngle;  // hanya frame Strike yang punya sudut sendiri
    public float weaponAngle;    // derajat, berlawanan arah jarum jam
    public float headAngle;      // kepala ikut rebah saat Form dan Death
    public bool isPuddle;        // badan masih atau sudah rebah: tanpa senjata, syal, dan api
}

// Posisi mata dan sumbu untuk satu varian kepala, relatif terhadap kepala.
[System.Serializable]
public class HeadAnchor
{
    public Sprite sprite;
    public Vector2 eyes;
    public Vector2 wickTip;
}

// Hasil impor kindler_anchors.json. Jangan diisi dengan tangan:
// ubah JSON-nya, lalu jalankan menu Wickbound > Impor Anchor Kindler.
public class KindlerAnchorData : ScriptableObject
{
    public BodyAnchor[] bodies;
    public HeadAnchor[] heads;

    public BodyAnchor FindBody(Sprite sprite)
    {
        foreach (BodyAnchor anchor in bodies)
        {
            if (anchor.sprite == sprite) return anchor;
        }

        return null;
    }

    public HeadAnchor FindHead(Sprite sprite)
    {
        foreach (HeadAnchor anchor in heads)
        {
            if (anchor.sprite == sprite) return anchor;
        }

        return null;
    }
}
