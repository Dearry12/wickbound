using UnityEngine;

// Senjata yang tergeletak di menara. Terambil saat Kindler mendekat, kalau tidak sedang bertarung.
[RequireComponent(typeof(SpriteRenderer))]
public class WeaponPickup : MonoBehaviour
{
    [SerializeField] private WeaponKind kind;
    [SerializeField] private KindlerWeapons player;
    [SerializeField] private PowerMoment moment;
    [SerializeField] private PowerIntro intro;
    [SerializeField] private int introLine; // petunjuk tombol di PowerMoment
    [SerializeField] private float range = 1.2f;
    [SerializeField] private Vector2 fightRange = new Vector2(8f, 5f);

    private KindlerMovement movement;
    private KindlerHealth health;

    private void Awake()
    {
        movement = player.GetComponent<KindlerMovement>();
        health = player.GetComponent<KindlerHealth>();
    }

    private void Update()
    {
        // Sudah dimiliki, misalnya dari simpanan.
        if (player.Has(kind))
        {
            gameObject.SetActive(false);
            return;
        }

        if (Vector2.Distance(transform.position, player.transform.position) > range) return;
        if (!movement.IsGrounded || movement.IsDashing || health.IsDying || PowerMoment.IsShowing) return;
        if (Enemy.AnyNear(transform.position, fightRange)) return;

        player.Give(kind);
        moment.Play(intro, transform.position, introLine);
    }
}
