using UnityEngine;

// Semua angka Melt, Wickline, dan Fuse Ride di satu aset.
[CreateAssetMenu(menuName = "Wickbound/Traversal Tuning")]
public class TraversalTuning : ScriptableObject
{
    [Header("Momentum: lebih cepat dari lari")]
    public float airDrag = 5f;       // pengurangan kecepatan per detik di udara
    public float airDragIdle = 14f;  // tanpa menekan arah
    public float groundDrag = 12f;   // di lantai sambil menekan arah yang sama: lajunya terbawa berlari
    public float brake = 45f;        // di lantai tanpa arah, atau saat menekan arah sebaliknya
    public float dashExitSpeed = 11f; // sisa laju Dash kalau arahnya tetap ditekan

    [Header("Kelonggaran di tepi pijakan")]
    public float cornerSlip = 0.35f; // kepala yang menyerempet sudut digeser ke samping
    public float ledgeStep = 0.3f;   // kaki yang hampir sampai diangkat ke atas pijakan
    public float landingMelt = 1.2f; // bawah + Dash setinggi ini di atas lantai menunggu mendarat, lalu Melt

    [Header("Melt: bawah + Dash di lantai")]
    public Vector2 meltSize = new Vector2(1f, 0.5f);
    public float meltStartSpeed = 12.5f;
    public float meltEndSpeed = 8f;  // sama dengan lari, jadi tidak tersendat saat berdiri
    public float meltTime = 0.55f;     // kira-kira 5 unit
    public float meltSafeTime = 0.15f; // kebal hanya di awal
    public float meltCooldown = 0.2f;
    public float meltSlopeGain = 22f;  // tambahan kecepatan per detik di turunan
    public float meltMaxSpeed = 18f;
    public float meltRiseHeight = 1.6f; // Strike saat keluar mengangkat Kindler

    [Header("Wickline: sumbu sebagai tali")]
    public float lineReach = 7f;
    public float lineBurnTime = 1.6f;
    public float lineTapTime = 0.15f;   // lebih singkat dari ini: ditarik langsung ke jangkarnya
    public float lineBuffer = 0.2f;
    public float lineShorten = 0.8f;    // talinya memendek sedikit supaya kaki lepas dari lantai
    public float linePush = 26f;        // dorongan arah saat berayun
    public float lineMaxSpeed = 16f;
    public float lineLaunch = 1.2f;     // kecepatan saat dilepas
    public float lineLaunchLift = 3.5f;
    public float pullSpeed = 22f;
    public float pullTime = 0.6f;       // paling lama
    public float pullExitSpeed = 12f;
    public float pullExitLift = 8f;
    public float pullArrive = 0.7f;
    public int markerButtonUses = 3;    // di bara dan musuh, ikon tombolnya hanya tampil selama pemakaian pertama
    public int letGoUses = 4;           // tulisan LET GO tampil selama ayunan pertama

    [Header("Fuse Ride: menjadi api di sepanjang sumbu ledak")]
    public float fuseCatch = 0.9f;
    public float fuseSpeed = 17f;
    public float fuseBodySize = 0.5f;
    public int fuseDamage = 1;
    public float fuseHitRadius = 0.7f;
    public float fuseExitSpeed = 13f;
    public float fuseRegrowTime = 4f;

    [Header("Kamera mendahului gerakan cepat")]
    public float cameraLead = 0.16f;  // detik ke depan
    public float cameraLeadMax = 2.5f;
    public float cameraRunLead = 0.1f; // saat berlari biasa
}
