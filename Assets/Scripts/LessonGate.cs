using UnityEngine;

// Pintu jeruji yang terbuka begitu sebuah gerakan berhasil dilakukan sekali, atau sebuah senjata sudah dimiliki.
// Yang sudah pernah bisa, misalnya dari simpanan, tidak menunggu.
[RequireComponent(typeof(Door))]
public class LessonGate : MonoBehaviour
{
    [SerializeField] private LessonLog log;
    [SerializeField] private Lesson lesson;
    [SerializeField] private KindlerWeapons weapons; // kalau diisi, pintunya menunggu senjata, bukan gerakan
    [SerializeField] private WeaponKind weapon;

    private Door door;
    private float age;

    private bool IsReady => weapons != null ? weapons.Has(weapon) : log.IsDone(lesson);

    private void Awake()
    {
        door = GetComponent<Door>();
    }

    private void Update()
    {
        age += Time.deltaTime;
        if (!IsReady) return;

        door.Open(age < 0.5f); // sudah bisa sejak awal: terbuka tanpa gerakan
        enabled = false;
    }
}
