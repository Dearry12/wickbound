using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Memutar EchoClip di dalam menu, dengan Image. Yang di dunia memakai Echo.
public class EchoImage : MonoBehaviour
{
    [SerializeField] private Material material; // abu dingin
    [SerializeField] private float pixelsPerUnit = 32f;
    [SerializeField] private float pause = 0.6f; // jeda sebelum diulang

    private readonly List<Image> parts = new List<Image>();
    private EchoClip clip;
    private float time;

    public EchoClip.Frame Shown { get; private set; }

    public void Play(EchoClip newClip)
    {
        if (clip == newClip) return;

        clip = newClip;
        time = 0f;
    }

    private void OnEnable() => time = 0f;

    private void Update()
    {
        int used = 0;
        if (clip != null)
        {
            time += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (time > clip.Length + pause) time = 0f;
            Shown = clip.At(time);
            foreach (EchoClip.Part part in Shown.parts) Show(used++, part);
        }

        for (int i = used; i < parts.Count; i++) parts[i].enabled = false;
    }

    private void Show(int index, EchoClip.Part part)
    {
        if (index == parts.Count)
        {
            var created = new GameObject("Part").AddComponent<Image>();
            created.transform.SetParent(transform, false);
            created.material = material;
            created.raycastTarget = false;
            parts.Add(created);
        }

        Image image = parts[index];
        Sprite sprite = part.sprite;
        image.enabled = true;
        image.sprite = sprite;

        // Ukuran dan titik tumpunya mengikuti sprite, jadi gambarnya sama persis dengan di dunia.
        RectTransform place = image.rectTransform;
        place.pivot = sprite.pivot / sprite.rect.size;
        place.sizeDelta = sprite.rect.size / sprite.pixelsPerUnit * pixelsPerUnit;
        place.anchoredPosition = part.position * pixelsPerUnit;
        place.localRotation = Quaternion.Euler(0f, 0f, part.angle);
        place.localScale = new Vector3(part.scale.x, part.scale.y, 1f);
    }
}
