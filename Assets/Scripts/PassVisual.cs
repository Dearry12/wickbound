using System;
using UnityEngine;

// Gambar untuk Pass the Flame: api yang melompat ke senjata baru,
// dan senjata yang mengelilingi Kindler seperti lilin selama pemain memilih.
public class PassVisual : MonoBehaviour
{
    [SerializeField] private KindlerPass pass;
    [SerializeField] private KindlerRig rig;
    [SerializeField] private Material material;
    [SerializeField] private Sprite candle;
    [SerializeField] private Sprite[] flame;

    [Header("Pilihan senjata")]
    [SerializeField] private float radius = 2.4f;
    [SerializeField] private float openTime = 0.12f; // detik waktu nyata
    [SerializeField] private float dimStrength = 0.65f;

    [Header("Api yang melompat")]
    [SerializeField] private float leapTime = 0.12f;
    [SerializeField] private float leapHeight = 0.9f;

    // Tirai gelapnya di atas dunia, tetapi di bawah Kindler.
    private const int DimOrder = 7;
    private const int SlotOrder = 31;
    private const float FrameTime = 0.09f;
    private const float PlantedDepth = 0.2f; // gagangnya masuk ke lilin

    private static readonly Color Unlit = new Color(0.68f, 0.72f, 0.8f);

    private class Slot
    {
        public WeaponKind kind;
        public SpriteRenderer candle;
        public SpriteRenderer weapon;
    }

    private KindlerWeapons weapons;
    private Slot[] slots;
    private SpriteRenderer dim;
    private SpriteRenderer cursor; // satu api, berpindah dari lilin ke lilin
    private SpriteRenderer title;
    private SpriteRenderer trait;
    private SpriteRenderer leap;
    private WeaponData shown;
    private Vector2 cursorPlace;
    private Vector2 leapFrom;
    private float leapTimer;
    private float open;

    private void Awake()
    {
        weapons = pass.GetComponent<KindlerWeapons>();
        Sprite square = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), Vector2.one * 0.5f, 4f);
        dim = CreatePart("Dim", DimOrder, square);
        dim.transform.localScale = new Vector3(24f, 14f, 1f); // sedikit lebih besar dari layar

        var kinds = (WeaponKind[])Enum.GetValues(typeof(WeaponKind));
        slots = Array.ConvertAll(kinds, kind => new Slot
        {
            kind = kind,
            weapon = CreatePart(kind + " Weapon", SlotOrder, null),
            candle = CreatePart(kind + " Candle", SlotOrder + 1, candle)
        });

        cursor = CreatePart("Cursor", SlotOrder + 2, null);
        title = CreatePart("Title", SlotOrder + 2, null);
        trait = CreatePart("Trait", SlotOrder + 2, null);
        leap = CreatePart("Leap", SlotOrder, null);
    }

    private void OnEnable() => pass.Passed += OnPassed;
    private void OnDisable() => pass.Passed -= OnPassed;

    private void OnPassed(Vector2 from, bool isPerfect)
    {
        leapFrom = from;
        leapTimer = leapTime;
        if (isPerfect) EffectPlayer.Play("ember_hop", from + Vector2.down * 0.7f);
    }

    // Setelah KindlerRig, supaya letak tangannya sudah benar.
    private void LateUpdate()
    {
        ShowLeap();

        open = Mathf.MoveTowards(open, pass.IsChoosing ? 1f : 0f, Time.unscaledDeltaTime / openTime);
        ShowChoice();
    }

    private Sprite Flame => flame[(int)(Time.unscaledTime / FrameTime) % flame.Length];

    private void ShowLeap()
    {
        leapTimer -= Time.deltaTime;
        leap.enabled = leapTimer > 0f;
        if (!leap.enabled) return;

        float progress = 1f - leapTimer / leapTime;
        Vector2 point = Vector2.Lerp(leapFrom, rig.HandPosition, progress) + Vector2.up * (Mathf.Sin(progress * Mathf.PI) * leapHeight);
        leap.sprite = Flame;
        leap.transform.position = PixelArt.Snap(point);
    }

    private void ShowChoice()
    {
        bool isVisible = open > 0f;
        Vector3 view = Camera.main.transform.position;
        dim.transform.position = new Vector3(view.x, view.y, 0f);
        dim.color = new Color(0f, 0f, 0f, open * dimStrength);
        dim.enabled = cursor.enabled = title.enabled = trait.enabled = isVisible;

        foreach (Slot slot in slots) slot.candle.enabled = slot.weapon.enabled = isVisible && weapons.Has(slot.kind);
        if (!isVisible || pass.Choice == null) return;

        Vector2 center = pass.transform.position;
        foreach (WeaponData weapon in weapons.Owned) PlaceSlot(weapon, center);

        cursor.sprite = Flame;
        cursor.transform.position = PixelArt.Snap(cursorPlace);
        ShowText(view);
    }

    private void PlaceSlot(WeaponData weapon, Vector2 center)
    {
        Slot slot = Array.Find(slots, item => item.kind == weapon.kind);
        bool isChosen = weapon == pass.Choice;

        // Mengembang keluar dari badan Kindler.
        Vector2 place = center + KindlerPass.SlotOf(weapon.kind) * (radius * open);
        float height = weapon.buttReach + weapon.tipReach;
        float bottom = place.y - height * 0.5f;

        slot.candle.transform.position = PixelArt.Snap(new Vector2(place.x, bottom));
        slot.weapon.sprite = weapon.inHand;
        slot.weapon.transform.rotation = Quaternion.Euler(0f, 0f, 90f); // berdiri tegak seperti lilin
        slot.weapon.transform.position = PixelArt.Snap(new Vector2(place.x, bottom + PlantedDepth + weapon.buttReach));
        slot.candle.color = slot.weapon.color = isChosen ? Color.white : Unlit;

        if (!isChosen) return;

        var tip = new Vector2(place.x, bottom + PlantedDepth + height);
        bool isFirst = open < 1f;
        cursorPlace = isFirst ? tip : Vector2.Lerp(cursorPlace, tip, 1f - Mathf.Exp(-30f * Time.unscaledDeltaTime));
    }

    // Nama dan satu baris gunanya, selalu di tempat yang sama di layar.
    private void ShowText(Vector3 view)
    {
        if (shown != pass.Choice)
        {
            shown = pass.Choice;
            title.sprite = PixelText.Get(GameText.Get(shown.title), TextLook.Title);
            trait.sprite = PixelText.Get(GameText.Get(shown.trait), TextLook.Label);
        }

        title.transform.position = PixelArt.Snap(new Vector2(view.x, view.y + 4.1f), PixelArt.World);
        trait.transform.position = PixelArt.Snap(new Vector2(view.x, view.y + 3.6f), PixelArt.World);
        title.color = trait.color = new Color(1f, 1f, 1f, open);
    }

    private SpriteRenderer CreatePart(string partName, int order, Sprite sprite)
    {
        var part = new GameObject(partName).AddComponent<SpriteRenderer>();
        part.transform.SetParent(transform, false);
        part.sharedMaterial = material;
        part.sortingOrder = order;
        part.sprite = sprite;
        part.enabled = false;
        return part;
    }
}
