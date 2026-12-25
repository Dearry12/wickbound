using UnityEngine;

// Nama-nama ini dipakai di simpanan, jadi jangan mengganti yang sudah ada.
public enum WeaponKind { Taper, TwinSparks, LongMatch, WaxLadle }

// Satu ayunan senjata di tangan Kindler. 0 derajat lurus ke depan, 90 ke atas.
[System.Serializable]
public struct WeaponSwing
{
    public float from;
    public float to;
    public float offFrom; // belati kedua. Sama dengan offTo: tidak ikut mengayun
    public float offTo;
    public float reach;   // didorong ke depan sejauh ini di tengah ayunan, untuk tusukan
}

// Satu senjata: bentuk pukulannya, dan apa yang dilakukannya pada bara.
// Angka yang sama untuk semua senjata tetap ada di CombatTuning.
[CreateAssetMenu(menuName = "Wickbound/Weapon")]
public class WeaponData : ScriptableObject
{
    public WeaponKind kind;
    public TextId title;
    public TextId trait; // satu kalimat di pilihan senjata

    [Header("Gambar")]
    public Sprite inHand;  // pivot-nya di gagang
    public Sprite inOffHand; // hanya Twin Sparks, di tangan satunya
    public float tipReach = 0.8f; // dari gagang ke ujungnya, dalam unit
    public float buttReach = 0.2f; // dari gagang ke pangkalnya
    public float carryAngle; // cara membawanya saat tidak menebas, dalam derajat
    public float offHandAngle;
    public bool carriedBehind; // dipanggul: digambar di belakang badan
    public Sprite picture; // dua kali lebih besar, untuk menu dan momen mendapatkannya
    public string slash = "slash"; // nama efek tebasannya: slash_1, slash_2, slash_3

    [Header("Strike")]
    public Vector2 hitboxSize = new Vector2(1.4f, 1.2f);
    public float hitboxOffset = 1f;
    public float cooldown = 0.26f;
    public int[] comboDamage = { 1, 1, 1 }; // satu angka untuk setiap tebasan dalam rangkaian
    public int heavyDamage = 3;

    [Header("Rasa pukulan: tidak mengubah kerusakan")]
    public WeaponSwing[] swings;       // satu untuk setiap tebasan. Kosong: mengikuti pose badan
    public float swingTime = 0.25f;    // panjang pose tebasannya, dalam detik
    public float[] hitStop = { 0.03f, 0.03f, 0.05f }; // waktu berhenti saat kena, untuk setiap tebasan
    public float heavyStop = 0.07f;
    public float shake = 0.05f;        // getaran kamera
    public float kick = 0.05f;         // kamera terdorong searah pukulan
    public float knockbackScale = 1f;
    public string hitEffect = "hit";
    public bool hitsStraight;          // tusukan: benturannya tidak ikut miring
    public float hitPitch = 1f;        // tinggi suara benturan
    public float swingPitch = 1f;
    public bool alwaysHeavySound;      // setiap pukulannya terdengar seperti tebasan ketiga

    [Header("Pukulan pembuka saat Perfect Pass")]
    public int openingDamage = 2;
    public float openingReach = 0.8f; // tambahan jangkauan ke depan

    [Header("Bara")]
    public bool leavesTwoEmbers;  // Dash meninggalkan dua bara kecil
    public float burstLine;       // lebih dari 0: ledakannya lurus ke depan sejauh ini, bukan melingkar
    public float coatTime;        // lebih dari 0: musuh yang kena terlapisi lilin selama ini
}
