using UnityEngine;

// Air kanal: memadamkan bara, dan mengembalikan Kindler ke tempat aman terakhir.
public class Water : MonoBehaviour
{
    [SerializeField] private KindlerHealth player;
    [SerializeField] private Vector2 size = new Vector2(20f, 3f); // titik objek ini di tengah permukaannya
    [SerializeField] private Sound splashSound;
    [SerializeField] private string splash = "ember_land";

    private const float Sink = 0.5f; // sedalam ini baru dihitung jatuh

    private void Update()
    {
        if (!player.IsDying && Covers((Vector2)player.transform.position + Vector2.down * (0.7f - Sink)))
        {
            Splash(player.transform.position.x);
            player.ReturnTo(Refuge.Exists ? Refuge.Position : (Vector2)player.transform.position + Vector2.up * 4f);
        }

        // Dari belakang, karena yang padam langsung keluar dari daftarnya.
        for (int i = Ember.Active.Count - 1; i >= 0; i--)
        {
            Ember ember = Ember.Active[i];
            if (Covers(ember.transform.position)) ember.Extinguish();
        }

        for (int i = ThrownEmber.Active.Count - 1; i >= 0; i--)
        {
            ThrownEmber thrown = ThrownEmber.Active[i];
            if (!Covers(thrown.transform.position)) continue;

            Splash(thrown.transform.position.x);
            thrown.PutOut();
        }
    }

    private bool Covers(Vector2 point)
    {
        Vector2 offset = point - (Vector2)transform.position;
        return Mathf.Abs(offset.x) <= size.x * 0.5f && offset.y <= 0f && offset.y >= -size.y;
    }

    private void Splash(float x)
    {
        EffectPlayer.Play(splash, new Vector2(x, transform.position.y));
        AudioManager.Play(splashSound);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.blue;
        Gizmos.DrawWireCube(transform.position + Vector3.down * size.y * 0.5f, size);
    }
}
