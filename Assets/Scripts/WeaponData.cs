using UnityEngine;

// Nama-nama ini dipakai di simpanan, jadi jangan mengganti yang sudah ada.
public enum WeaponKind { Taper, TwinSparks, LongMatch, WaxLadle }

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

    [Header("Pukulan pembuka saat Perfect Pass")]
    public int openingDamage = 2;
    public float openingReach = 0.8f; // tambahan jangkauan ke depan

    [Header("Bara")]
    public bool leavesTwoEmbers;  // Dash meninggalkan dua bara kecil
    public float burstLine;       // lebih dari 0: ledakannya lurus ke depan sejauh ini, bukan melingkar
    public float coatTime;        // lebih dari 0: musuh yang kena terlapisi lilin selama ini
}
