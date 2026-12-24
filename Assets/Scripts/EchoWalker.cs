using System.Collections.Generic;
using UnityEngine;

// Bayangan para Kindler terdahulu di latar: berjalan ke atas satu per satu. Tidak ada yang turun.
public class EchoWalker : MonoBehaviour
{
    [SerializeField] private EchoClip clip;
    [SerializeField] private Material material;
    [SerializeField] private Vector2 travel = new Vector2(14f, 6f);
    [SerializeField] private float walkTime = 8f;
    [SerializeField] private float restTime = 2f;
    [SerializeField] private float offset;
    [SerializeField] private float strength = 0.35f;
    [SerializeField] private float scale = 0.7f;
    [SerializeField] private float clipFrom = 0.5f; // bagian rekaman yang sedang berjalan
    [SerializeField] private float clipTo = 1.1f;
    [SerializeField] private int sortingOrder = -30;

    private readonly List<SpriteRenderer> parts = new List<SpriteRenderer>();

    private void Update()
    {
        float time = Mathf.Repeat(Time.time + offset, walkTime + restTime);
        float part = Mathf.Clamp01(time / walkTime);
        float alpha = Mathf.Clamp01(Mathf.Min(time, walkTime - time)) * strength;

        EchoClip.Frame frame = clip.At(clipFrom + Mathf.Repeat(time * 0.6f, clipTo - clipFrom));
        int used = 0;
        if (alpha > 0f)
        {
            foreach (EchoClip.Part piece in frame.parts) Show(used++, piece, frame.root, part, alpha);
        }

        for (int i = used; i < parts.Count; i++) parts[i].enabled = false;
    }

    private void Show(int index, EchoClip.Part piece, Vector2 root, float progress, float alpha)
    {
        if (index == parts.Count)
        {
            var created = new GameObject("Part").AddComponent<SpriteRenderer>();
            created.transform.SetParent(transform, false);
            created.sharedMaterial = material;
            created.sortingOrder = sortingOrder;
            created.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            parts.Add(created);
        }

        SpriteRenderer shown = parts[index];
        shown.enabled = true;
        shown.sprite = piece.sprite;
        shown.color = new Color(1f, 1f, 1f, alpha);
        shown.transform.localPosition = (Vector3)(travel * progress + (piece.position - root) * scale) + Vector3.back * (index * 0.001f);
        shown.transform.localRotation = Quaternion.Euler(0f, 0f, piece.angle);
        shown.transform.localScale = new Vector3(piece.scale.x * scale, piece.scale.y * scale, 1f);
    }
}
