using System;
using UnityEngine;
using UnityEngine.UI;

// Ember Throw dan Wildfire: ikon, tombol, dan biayanya. Tersembunyi sampai didapat.
// Bingkai menyala berarti siap. Kalau Wick kurang, ikonnya redup dan alasannya ditulis.
public class HudSkills : MonoBehaviour
{
    [Serializable]
    private struct Slot
    {
        public Skill skill;
        public RectTransform root;
        public Image frame;
        public Image icon;
        public Text cost;
    }

    [SerializeField] private KindlerSkills target;
    [SerializeField] private CombatTuning tuning;
    [SerializeField] private HudWick wick;
    [SerializeField] private Slot[] slots;
    [SerializeField] private Sprite readyFrame;
    [SerializeField] private Sprite restFrame;
    [SerializeField] private Text message;

    private static readonly Color Ready = Color.white;
    private static readonly Color Resting = new Color(0.7f, 0.72f, 0.8f, 0.45f);

    private const float ShakeTime = 0.3f;
    private const float MessageTime = 1.2f;

    private Vector2[] restPositions;
    private Skill shaking;
    private float shakeTimer;
    private float messageTimer;

    private void Awake()
    {
        restPositions = new Vector2[slots.Length];
        for (int i = 0; i < slots.Length; i++)
        {
            restPositions[i] = slots[i].root.anchoredPosition;
            slots[i].cost.text = slots[i].skill == Skill.EmberThrow ? tuning.throwCost.ToString("0") : GameText.Get(TextId.All);
        }

        message.text = GameText.Get(TextId.NotEnoughWick);
    }

    private void OnEnable() => target.Failed += OnFailed;
    private void OnDisable() => target.Failed -= OnFailed;

    private void Update()
    {
        shakeTimer -= Time.deltaTime;
        messageTimer -= Time.deltaTime;
        message.enabled = messageTimer > 0f;

        for (int i = 0; i < slots.Length; i++)
        {
            Slot slot = slots[i];
            bool isReady = target.IsReady(slot.skill);
            bool isShaking = shakeTimer > 0f && slot.skill == shaking;

            slot.root.gameObject.SetActive(target.Has(slot.skill));
            slot.frame.sprite = isReady ? readyFrame : restFrame;
            slot.icon.color = isReady ? Ready : Resting;

            // Bergeser tepat satu piksel ke kiri dan ke kanan.
            float offset = isShaking ? Mathf.Sign(Mathf.Sin(shakeTimer * 80f)) : 0f;
            slot.root.anchoredPosition = restPositions[i] + Vector2.right * offset;
        }
    }

    private void OnFailed(Skill skill)
    {
        shaking = skill;
        shakeTimer = ShakeTime;
        messageTimer = MessageTime;
        wick.Refuse();
    }
}
