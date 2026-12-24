using System.Collections.Generic;
using UnityEngine;

// Sumbu ledak yang terentang di ruangan. Kindler bisa melesat di sepanjangnya.
// Bagian yang sudah dilewati habis terbakar, lalu tumbuh lagi.
[RequireComponent(typeof(LineRenderer))]
public class Fuse : MonoBehaviour
{
    private static readonly List<Fuse> all = new List<Fuse>();

    [SerializeField] private Vector2[] points = { Vector2.zero, Vector2.right * 6f }; // dihitung dari objek ini
    [SerializeField] private TraversalTuning tuning;
    [SerializeField] private SpriteRenderer spark;
    [SerializeField] private Sprite[] sparkFrames;
    [SerializeField] private float sparkSpeed = 5f; // percikan kecil yang menunjukkan arah jalurnya

    private const float GrowTime = 0.5f;

    private LineRenderer line;
    private float[] distances; // jarak setiap titik dari pangkal
    private float burnedFrom;
    private float burnedTo;
    private float regrowTimer;
    private bool isRidden;

    public static IReadOnlyList<Fuse> All => all;
    public bool IsReady => !isRidden && regrowTimer <= 0f;
    public float Length => distances[distances.Length - 1];

    private void Awake()
    {
        line = GetComponent<LineRenderer>();
        distances = new float[points.Length];
        for (int i = 1; i < points.Length; i++) distances[i] = distances[i - 1] + Vector2.Distance(points[i - 1], points[i]);
        burnedFrom = burnedTo = 0f;
        Draw(1f);
    }

    private void OnEnable() => all.Add(this);
    private void OnDisable() => all.Remove(this);

    private void Update()
    {
        spark.enabled = IsReady;
        if (IsReady)
        {
            float place = Mathf.Repeat(Time.time * sparkSpeed, Length);
            spark.transform.position = PixelArt.Snap(PointAt(place));
            spark.sprite = sparkFrames[(int)(Time.time * 12f) % sparkFrames.Length];
            return;
        }

        if (isRidden) return;
        regrowTimer -= Time.deltaTime;
        if (regrowTimer <= GrowTime) Draw(1f - Mathf.Clamp01(regrowTimer / GrowTime));
    }

    public Vector2 PointAt(float distance)
    {
        int i = SegmentAt(distance);
        float span = distances[i + 1] - distances[i];
        return (Vector2)transform.position + Vector2.Lerp(points[i], points[i + 1], (distance - distances[i]) / span);
    }

    // Arah maju di titik ini.
    public Vector2 TangentAt(float distance)
    {
        int i = SegmentAt(distance);
        return (points[i + 1] - points[i]).normalized;
    }

    private int SegmentAt(float distance)
    {
        for (int i = 0; i < points.Length - 2; i++)
        {
            if (distance < distances[i + 1]) return i;
        }

        return points.Length - 2;
    }

    public Vector2 ClosestPoint(Vector2 position, out float distance)
    {
        Vector2 local = position - (Vector2)transform.position;
        Vector2 best = points[0];
        float bestGap = float.PositiveInfinity;
        distance = 0f;

        for (int i = 0; i < points.Length - 1; i++)
        {
            Vector2 segment = points[i + 1] - points[i];
            float along = Mathf.Clamp01(Vector2.Dot(local - points[i], segment) / segment.sqrMagnitude);
            Vector2 point = points[i] + segment * along;
            float gap = Vector2.Distance(point, local);
            if (gap >= bestGap) continue;

            best = point;
            bestGap = gap;
            distance = distances[i] + segment.magnitude * along;
        }

        return best + (Vector2)transform.position;
    }

    public void BeginRide(float distance)
    {
        isRidden = true;
        burnedFrom = burnedTo = distance;
    }

    public void BurnTo(float distance)
    {
        burnedFrom = Mathf.Min(burnedFrom, distance);
        burnedTo = Mathf.Max(burnedTo, distance);
        Draw(0f);
    }

    public void EndRide()
    {
        isRidden = false;
        regrowTimer = tuning.fuseRegrowTime;
        burnedFrom = 0f;
        burnedTo = Length;
        Draw(0f);
    }

    // Menggambar sisa sumbunya. grown: 1 utuh, 0 yang terbakar hilang.
    private void Draw(float grown)
    {
        // Sisa di depan Kindler selalu satu potong, karena ia berjalan ke satu arah sampai lepas.
        bool isForward = Length - burnedTo >= burnedFrom;
        float from = grown > 0f ? 0f : isForward ? burnedTo : 0f;
        float to = grown > 0f ? Length * grown : isForward ? Length : burnedFrom;

        var shape = new List<Vector3> { PointAt(from) };
        for (int i = 0; i < points.Length; i++)
        {
            if (distances[i] > from && distances[i] < to) shape.Add(points[i] + (Vector2)transform.position);
        }

        shape.Add(PointAt(to));
        line.positionCount = shape.Count;
        line.SetPositions(shape.ToArray());
        line.enabled = to - from > 0.05f;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.96f, 0.6f, 0.14f);
        for (int i = 1; i < points.Length; i++) Gizmos.DrawLine((Vector2)transform.position + points[i - 1], (Vector2)transform.position + points[i]);
    }
}
