using UnityEngine;

// Suara menu. Satu bunyi untuk satu tekanan tombol: kembali mengalahkan memilih, memilih mengalahkan pindah.
// Berjalan paling akhir, setelah semua halaman selesai bereaksi.
[DefaultExecutionOrder(300)]
public class MenuSounds : MonoBehaviour
{
    private enum Kind { None, Move, Choose, Back }

    [SerializeField] private Sound move;
    [SerializeField] private Sound choose;
    [SerializeField] private Sound back;
    [SerializeField] private Sound effectSample; // contoh saat volume efek suara digeser

    private static MenuSounds instance;
    private static Kind wanted;

    private void Awake()
    {
        instance = this;
        wanted = Kind.None;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public static void Move() => Want(Kind.Move);
    public static void Choose() => Want(Kind.Choose);
    public static void Back() => Want(Kind.Back);

    // Langsung diputar, supaya terdengar pada volume barunya.
    public static void SampleEffect()
    {
        if (instance != null) AudioManager.Play(instance.effectSample);
    }

    private static void Want(Kind kind)
    {
        if (kind > wanted) wanted = kind;
    }

    private void LateUpdate()
    {
        if (wanted == Kind.Move) AudioManager.Play(move);
        else if (wanted == Kind.Choose) AudioManager.Play(choose);
        else if (wanted == Kind.Back) AudioManager.Play(back);
        wanted = Kind.None;
    }
}
