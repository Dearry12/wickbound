using UnityEngine;

public class KindlerRig : MonoBehaviour
{
    // Satu baris data: "kalau badan menampilkan sprite ini, kepala ada di sini"
    [System.Serializable]
    public class FrameAnchor
    {
        public Sprite bodySprite;
        public Vector2 headOffset;
    }

    public SpriteRenderer body;      // badan (yang dianimasikan)
    public Transform head;           // kepala (anak dari badan)
    public FrameAnchor[] frames;     // daftar data per frame

    // LateUpdate jalan SETELAH Animator mengganti sprite,
    // jadi kita selalu membaca frame yang benar
    void LateUpdate()
    {
        foreach (FrameAnchor f in frames)
        {
            if (f.bodySprite == body.sprite)
            {
                head.localPosition = f.headOffset;
                return;
            }
        }
    }
}