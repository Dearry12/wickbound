using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Tungku The Beacon Spire. Setelah The Snuffer kalah, Dash ke dalamnya mengakhiri game.
[RequireComponent(typeof(SpriteRenderer))]
public class Furnace : MonoBehaviour
{
    [SerializeField] private KindlerMovement player;
    [SerializeField] private GameObject seal;

    [Header("Dunia menyala")]
    [SerializeField] private Light2D worldLight;
    [SerializeField] private float litIntensity = 0.6f;
    [SerializeField] private float riseTime = 3f;
    [SerializeField] private Color litColor = new Color(0.96f, 0.60f, 0.14f);

    [Header("Yang tersisa")]
    [SerializeField] private GameObject lastEmber;
    [SerializeField] private SpriteRenderer effigy;
    [SerializeField] private float effigyDelay = 2f;
    [SerializeField] private float effigyWakeTime = 1.5f;

    // Didengarkan oleh suara.
    public event Action Lit;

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
        if (effigy != null) effigyColor = effigy.color;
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
    }

    private void Ignite()
    {
        isLit = true;
        Lit?.Invoke();
        sprite.color = litColor;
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

    // Tampilan sementara untuk prototipe.
    private void OnGUI()
    {
        if (!isLit || timer < riseTime) return;

        var style = new GUIStyle(GUI.skin.label) { fontSize = Screen.height / 22 };
        var area = new Rect(Screen.width * 0.3f, Screen.height * 0.4f, Screen.width * 0.6f, Screen.height / 8f);
        GUI.Label(area, "The Wickwell menyala kembali.", style);
    }
}