using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Tungku The Beacon Spire. Setelah The Snuffer kalah, Dash ke dalamnya mengakhiri game.
[RequireComponent(typeof(SpriteRenderer))]
public class Furnace : MonoBehaviour
{
    [SerializeField] private KindlerMovement player;
    [SerializeField] private GameObject seal;
    [SerializeField] private GameObject fire;

    [Header("Dunia menyala")]
    [SerializeField] private Light2D worldLight;
    [SerializeField] private float litIntensity = 0.6f;
    [SerializeField] private float riseTime = 3f;
    [SerializeField] private Color litColor = new Color(0.96f, 0.60f, 0.14f);

    [Header("Yang tersisa")]
    [SerializeField] private GameObject lastEmber;
    [SerializeField] private SpriteRenderer effigy;
    [SerializeField] private WarmEffigy[] warmEffigies = new WarmEffigy[0]; // yang ditemukan pemain
    [SerializeField] private SpriteRenderer[] guests = new SpriteRenderer[0]; // satu untuk setiap warga yang dihangatkan
    [SerializeField] private float effigyDelay = 2f;
    [SerializeField] private float effigyWakeTime = 1.5f;

    // Didengarkan oleh suara.
    public event Action Lit;

    // Cahaya sudah memenuhi dunia. Dibaca oleh kalimat penutup.
    public bool IsLit => isLit;
    public bool IsWorldLit => isLit && timer >= riseTime;

    private SpriteRenderer sprite;
    private Collider2D playerBody;
    private bool isLit;
    private float timer;
    private float darkIntensity;
    private Color effigyColor;

    // Tungku hanya bisa dimasuki setelah sumbatnya hilang, dan hanya lewat Dash.
    private bool CanEnter => player.IsDashing && (seal == null || !seal.activeSelf);

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        if (player != null) playerBody = player.GetComponent<Collider2D>();
        if (lastEmber != null) lastEmber.SetActive(false);
        if (fire != null) fire.SetActive(false);
        if (effigy != null) effigyColor = effigy.color;
        foreach (SpriteRenderer guest in guests) guest.color = Color.clear;
    }

    private void Update()
    {
        if (!isLit)
        {
            if (player != null && CanEnter && Touching()) Ignite();
            return;
        }

        timer += Time.deltaTime;

        if (worldLight != null)
        {
            worldLight.intensity = Mathf.Lerp(darkIntensity, litIntensity, timer / riseTime);
        }

        // Satu Soot Effigy perlahan menghangat: kota mulai hidup lagi.
        if (effigy != null && timer > effigyDelay)
        {
            effigy.color = Color.Lerp(effigyColor, litColor, (timer - effigyDelay) / effigyWakeTime);
        }

        WakeGuests();
    }

    // Warga yang dihangatkan pemain di tempat tersembunyi datang satu per satu, sudah menyala.
    private void WakeGuests()
    {
        int shown = 0;
        foreach (WarmEffigy found in warmEffigies)
        {
            if (!found.IsWarm || shown >= guests.Length) continue;

            float start = effigyDelay + effigyWakeTime * (shown + 1) * 0.6f;
            guests[shown].color = Color.Lerp(Color.clear, litColor, (timer - start) / effigyWakeTime);
            shown++;
        }
    }

    private void Ignite()
    {
        isLit = true;
        Lit?.Invoke();
        sprite.color = litColor;
        if (fire != null) fire.SetActive(true);
        if (worldLight != null) darkIntensity = worldLight.intensity;

        // Kindler masuk ke tungku dan tidak keluar lagi.
        player.Teleport(player.transform.position);
        player.enabled = false;
        foreach (SpriteRenderer part in player.GetComponentsInChildren<SpriteRenderer>())
            part.enabled = false;

        var strike = player.GetComponent<KindlerStrike>();
        if (strike != null) strike.enabled = false;

        // Bara terakhir tidak pernah padam.
        if (lastEmber != null) lastEmber.SetActive(true);
    }

    // Cukup bersentuhan dengan tungku, tidak perlu masuk sampai ke tengah.
    private bool Touching()
    {
        if (playerBody == null) return false;

        Bounds furnace = sprite.bounds;
        Bounds kindler = playerBody.bounds;
        return kindler.max.x >= furnace.min.x && kindler.min.x <= furnace.max.x
            && kindler.max.y >= furnace.min.y && kindler.min.y <= furnace.max.y;
    }
}
