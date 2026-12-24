using System;
using System.Collections.Generic;
using UnityEngine;

// Musuh yang memakai gerakan Kindler sendiri: rekaman Echo diputar menurut keadaan Enemy.
public class EchoBody : MonoBehaviour
{
    [Serializable]
    private struct Pose
    {
        public string name;
        public EchoClip clip;
        public float from; // detik di rekamannya
        public float to;
        public bool loop;
    }

    private static readonly Color Soot = new Color(0.08f, 0.08f, 0.11f);

    [SerializeField] private Enemy enemy;
    [SerializeField] private Pose[] poses;
    [SerializeField] private Material material;
    [SerializeField] private int sortingOrder = 1;
    [SerializeField] private float feet = 0.7f; // titik rekaman berada setinggi badan, bukan di kaki

    private readonly List<SpriteRenderer> parts = new List<SpriteRenderer>();
    private Pose pose;
    private float time;
    private float fade = 1f;

    // 1 tampak penuh, 0 hilang. Dipakai saat ia akhirnya padam.
    public float Fade { set => fade = value; }

    private void LateUpdate()
    {
        if (pose.name != enemy.Pose) Switch(enemy.Pose);

        float length = pose.to - pose.from;
        float progress = enemy.PoseProgress;
        time += Time.deltaTime;
        float shown = progress >= 0f ? Mathf.Min(progress, 0.999f) * length : pose.loop ? Mathf.Repeat(time, length) : Mathf.Min(time, length - 0.01f);

        EchoClip.Frame frame = pose.clip.At(pose.from + shown);
        int used = 0;
        foreach (EchoClip.Part part in frame.parts) Show(used++, part, frame.root);
        for (int i = used; i < parts.Count; i++) parts[i].enabled = false;
    }

    private void Switch(string poseName)
    {
        foreach (Pose candidate in poses)
        {
            if (candidate.name == poseName) pose = candidate;
        }

        time = 0f;
    }

    private void Show(int index, EchoClip.Part part, Vector2 root)
    {
        if (index == parts.Count)
        {
            var created = new GameObject("Part").AddComponent<SpriteRenderer>();
            created.transform.SetParent(transform, false);
            created.sharedMaterial = material;
            created.sortingOrder = sortingOrder;
            parts.Add(created);
        }

        float side = enemy.Facing < 0f ? -1f : 1f;
        Vector2 offset = part.position - root;
        SpriteRenderer shown = parts[index];
        shown.sprite = part.sprite;

        // Kedipan dan aba-aba dicampurkan ke warna lilinnya oleh shader. Alpha adalah kekuatannya.
        shown.enabled = fade > 0f;
        shown.color = fade < 1f ? new Color(Soot.r, Soot.g, Soot.b, 1f - fade) : enemy.FlashTint(0.85f);

        // Badan musuh berupa kotak yang diskalakan. Gambarnya tidak boleh ikut melar.
        Vector2 center = enemy.transform.position;
        float bottom = center.y - enemy.transform.lossyScale.y * 0.5f;
        Transform place = shown.transform;
        place.SetPositionAndRotation(PixelArt.Snap(new Vector2(center.x + offset.x * side, bottom + feet + offset.y)), Quaternion.Euler(0f, 0f, part.angle * side));
        Vector3 size = transform.lossyScale;
        place.localScale = new Vector3(part.scale.x * side / size.x, part.scale.y / size.y, 1f);
        place.position += Vector3.back * (index * 0.001f);
    }
}
