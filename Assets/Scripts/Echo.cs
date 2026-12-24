using System.Collections.Generic;
using UnityEngine;

// Echo di dunia: bayangan lilin yang memperagakan satu gerakan berulang-ulang.
public class Echo : MonoBehaviour
{
    [SerializeField] private EchoClip clip;
    [SerializeField] private Material material; // abu dingin
    [SerializeField] private float pause = 0.8f; // jeda sebelum diulang
    [SerializeField] private float fadeTime = 0.4f;
    [SerializeField] private float strength = 0.75f;
    [SerializeField] private bool facesLeft;

    private const int BaseOrder = 3; // di depan musuh, di belakang Kindler

    private readonly List<SpriteRenderer> parts = new List<SpriteRenderer>();
    private float time;
    private float alpha;

    public bool IsShown { get; set; }
    public float Speed { get; set; } = 1f; // diperlambat kalau pemain belum berhasil
    public bool IsVisible => alpha > 0f;

    public bool IsHeld(GameAction action) => IsVisible && time <= clip.Length && EchoClip.IsHeld(clip.At(time), action);

    private void Update()
    {
        alpha = Mathf.MoveTowards(alpha, IsShown ? 1f : 0f, Time.deltaTime / fadeTime);
        if (alpha <= 0f) time = 0f;
        else time += Time.deltaTime * Speed;
        if (time > clip.Length + pause) time = 0f;

        int used = 0;
        if (alpha > 0f)
        {
            // Muncul dan hilang perlahan di awal dan akhir peragaan.
            float ends = Mathf.Clamp01(Mathf.Min(time / 0.2f, (clip.Length + pause - time) / 0.3f));
            foreach (EchoClip.Part part in clip.At(time).parts) Show(used++, part, alpha * ends * strength);
        }

        for (int i = used; i < parts.Count; i++) parts[i].enabled = false;
    }

    private void Show(int index, EchoClip.Part part, float partAlpha)
    {
        if (index == parts.Count)
        {
            var created = new GameObject("Part").AddComponent<SpriteRenderer>();
            created.transform.SetParent(transform, false);
            created.sharedMaterial = material;
            parts.Add(created);
        }

        float side = facesLeft ? -1f : 1f;
        SpriteRenderer shown = parts[index];
        shown.enabled = true;
        shown.sprite = part.sprite;
        shown.sortingOrder = BaseOrder;
        shown.color = new Color(1f, 1f, 1f, partAlpha);
        Transform place = shown.transform;
        place.localPosition = new Vector3(part.position.x * side, part.position.y, -index * 0.001f);
        place.localRotation = Quaternion.Euler(0f, 0f, part.angle * side);
        place.localScale = new Vector3(part.scale.x * side, part.scale.y, 1f);
    }
}
