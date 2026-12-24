using System;
using UnityEngine;
using UnityEngine.UI;

// Ikon kemampuan di bawah bar Wick. Muncul setelah didapat, dan redup selama belum bisa dipakai.
public class HudSkills : MonoBehaviour
{
    [Serializable]
    private struct Slot
    {
        public Skill skill;
        public Image icon;
    }

    [SerializeField] private KindlerSkills target;
    [SerializeField] private Slot[] slots;
    [SerializeField] private float dimAlpha = 0.3f;

    // Ikonnya bergetar sesaat kalau dipakai saat Wick kurang.
    [SerializeField] private float shakeTime = 0.25f;

    private Vector2[] restPositions;
    private Skill shaking;
    private float shakeTimer;

    private void Awake()
    {
        restPositions = new Vector2[slots.Length];
        for (int i = 0; i < slots.Length; i++) restPositions[i] = slots[i].icon.rectTransform.anchoredPosition;
    }

    private void OnEnable() => target.Failed += OnFailed;
    private void OnDisable() => target.Failed -= OnFailed;

    private void Update()
    {
        shakeTimer -= Time.deltaTime;

        for (int i = 0; i < slots.Length; i++)
        {
            Slot slot = slots[i];
            bool isShaking = shakeTimer > 0f && slot.skill == shaking;

            slot.icon.enabled = target.Has(slot.skill);
            slot.icon.color = new Color(1f, 1f, 1f, target.IsReady(slot.skill) ? 1f : dimAlpha);

            // Bergeser tepat satu piksel ke kiri dan ke kanan.
            float offset = isShaking ? Mathf.Sign(Mathf.Sin(shakeTimer * 80f)) : 0f;
            slot.icon.rectTransform.anchoredPosition = restPositions[i] + Vector2.right * offset;
        }
    }

    private void OnFailed(Skill skill)
    {
        shaking = skill;
        shakeTimer = shakeTime;
    }
}
