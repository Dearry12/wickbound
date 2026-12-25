using System;
using System.Collections.Generic;
using UnityEngine;

// Wickline: sumbu di kepala dilempar ke titik menyala terdekat menurut arah yang ditekan.
// Ketuk untuk ditarik ke sana. Tahan untuk berayun, lalu lepas untuk terlontar.
[RequireComponent(typeof(KindlerMovement), typeof(Rigidbody2D))]
public class KindlerWickline : MonoBehaviour, IKindlerMove
{
    [SerializeField] private TraversalTuning tuning;
    [SerializeField] private LayerMask groundLayer;

    // Didengarkan oleh gambar, suara, dan pelajaran.
    public event Action Thrown;
    public event Action Released;
    public event Action Missed; // tombolnya ditekan, tetapi tidak ada yang bisa dipegang

    private const float BlockedTime = 0.08f;
    private const float MinReach = 1f;
    private const float RegrabTime = 0.25f;

    // Saat yang baik untuk melepas: sudah lewat dari bawah jangkar, dan masih melaju ke atas.
    private const float ReleasePast = 0.4f; // bagian dari panjang tali, ke samping
    private const float ReleaseRise = 2f;

    // Sebuah jangkar: pelita, bara, musuh ringan, atau titik terdekat di sumbu ledak.
    private struct Target
    {
        public Component source;
        public Vector2 offset;
        public bool Exists => source != null;
        public Vector2 Position => (Vector2)source.transform.position + offset;
    }

    private KindlerMovement movement;
    private KindlerFuse fuse;
    private KindlerMelt melt;
    private KindlerHealth health;
    private Rigidbody2D body;
    private Target aimed;
    private Target held;
    private Vector2 lastPosition;
    private float length;
    private float shortLength;
    private float time;
    private float buffer;
    private float blockedTimer;
    private float regrabTime;
    private bool isPulling;
    private Component lastSource;

    // Jangkar yang sudah mengembalikan Dash sejak terakhir menapak.
    private readonly HashSet<Component> spent = new HashSet<Component>();

    public bool IsOnLine { get; private set; }
    public int Uses { get; private set; }
    public bool IsPulling => IsOnLine && isPulling;
    public float Burned => Mathf.Clamp01(time / tuning.lineBurnTime); // 1 berarti talinya habis
    public Vector2 AnchorPosition => lastPosition;

    // Untuk penanda: jangkar yang akan dipilih kalau tombolnya ditekan sekarang.
    public bool HasAim => aimed.Exists;
    public Vector2 AimPosition => aimed.Position;
    public Component AimSource => aimed.source;
    public Component HeldSource => held.source;

    // Kecepatan Kindler kalau talinya dilepas sekarang.
    public Vector2 LaunchVelocity
    {
        get
        {
            Vector2 velocity = body.linearVelocity;
            if (isPulling) return velocity;

            velocity *= tuning.lineLaunch;
            if (velocity.y > 0f) velocity.y += tuning.lineLaunchLift;
            return velocity;
        }
    }

    public bool IsGoodRelease
    {
        get
        {
            if (!IsOnLine || isPulling || time < tuning.lineTapTime || body.linearVelocity.y < ReleaseRise) return false;
            return (body.position.x - lastPosition.x) * Mathf.Sign(body.linearVelocity.x) > length * ReleasePast;
        }
    }

    // Cukup dekat dan tidak terhalang dinding, ke arah mana pun.
    public bool CanReach(Vector2 point)
    {
        float distance = Vector2.Distance(point, body.position);
        return distance >= MinReach && distance <= tuning.lineReach && !IsBehindWall(point);
    }

    private void Awake()
    {
        movement = GetComponent<KindlerMovement>();
        fuse = GetComponent<KindlerFuse>();
        melt = GetComponent<KindlerMelt>();
        health = GetComponent<KindlerHealth>();
        body = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        if (movement.IsGrounded) spent.Clear();

        buffer -= Time.deltaTime;
        if (KindlerInput.LinePressed) buffer = tuning.lineBuffer;

        bool isBusy = IsOnLine || fuse.IsRiding || health.IsDying || KindlerInput.IsBlocked || !melt.HasRoom();
        aimed = isBusy ? default : FindTarget();
        if (buffer > 0f && aimed.Exists) Throw();
        else if (KindlerInput.LinePressed && !isBusy) Missed?.Invoke();

        // Dilepas: sebentar saja berarti ditarik, lebih lama berarti terlontar.
        if (!IsOnLine || isPulling || KindlerInput.LineHeld) return;
        if (time < tuning.lineTapTime) isPulling = true;
        else LetGo();
    }

    private void Throw()
    {
        held = aimed;
        aimed = default;
        buffer = 0f;
        time = 0f;
        blockedTimer = 0f;
        lastPosition = held.Position;
        length = Vector2.Distance(held.Position, body.position);
        shortLength = length * tuning.lineShorten;
        IsOnLine = true;
        Uses++;

        // Berayun hanya masuk akal kalau jangkarnya di atas dan diam. Yang lain selalu ditarik.
        bool isAbove = held.Position.y > body.position.y + 1.2f;
        isPulling = !isAbove || held.source is Enemy || held.source is Fuse;

        movement.TakeOver(this);
        if (spent.Add(held.source)) movement.RestoreDash();
        Thrown?.Invoke();
    }

    public void Step(float step)
    {
        time += step;

        // Baranya padam atau musuhnya kalah: ayunannya putus.
        bool isGone = !held.Exists || !held.source.gameObject.activeInHierarchy || (held.source is Enemy enemy && enemy.IsDefeated);
        if (!isGone) lastPosition = held.Position;

        // Sedang ditarik: tetap sampai ke tempat terakhirnya.
        if ((isGone && !isPulling) || time >= tuning.lineBurnTime)
        {
            LetGo();
            return;
        }

        if (movement.TryUseJump())
        {
            Finish(new Vector2(body.linearVelocity.x, Mathf.Max(body.linearVelocity.y, movement.JumpSpeed)));
            return;
        }

        if (isPulling) Pull(step);
        else Swing(step);
    }

    private void Pull(float step)
    {
        Vector2 toAnchor = lastPosition - body.position;
        Vector2 direction = toAnchor.normalized;
        body.gravityScale = 0f;

        // Terhalang dinding: jangan menempel selamanya.
        blockedTimer = body.linearVelocity.magnitude < tuning.pullSpeed * 0.3f && time > step * 2f ? blockedTimer + step : 0f;

        if (toAnchor.magnitude <= tuning.pullArrive + tuning.pullSpeed * step)
        {
            if (held.source is Fuse line && fuse.TryRide(line, lastPosition, direction)) return;

            Finish(ExitVelocity(direction));
            return;
        }

        if (blockedTimer > BlockedTime || time > tuning.pullTime)
        {
            Finish(direction * 4f);
            return;
        }

        body.linearVelocity = direction * tuning.pullSpeed;
        if (Mathf.Abs(direction.x) > 0.2f) movement.Face(Mathf.Sign(direction.x));
    }

    private Vector2 ExitVelocity(Vector2 direction)
    {
        // Di depan musuh Kindler berhenti, siap memukul.
        if (held.source is Enemy) return new Vector2(direction.x * 2f, 5f);

        return new Vector2(direction.x * tuning.pullExitSpeed, Mathf.Max(tuning.pullExitLift, direction.y * tuning.pullExitSpeed));
    }

    // Bandul: kecepatannya bebas, lalu ditarik kembali ke lingkaran sepanjang tali.
    private void Swing(float step)
    {
        body.gravityScale = 0f;
        length = Mathf.MoveTowards(length, shortLength, 8f * step);

        Vector2 velocity = body.linearVelocity;
        velocity.y -= movement.Gravity * step;
        velocity.x += KindlerInput.Move * tuning.linePush * step;

        Vector2 next = body.position + velocity * step;
        Vector2 fromAnchor = next - held.Position;
        if (fromAnchor.magnitude > length) next = held.Position + fromAnchor.normalized * length;

        body.linearVelocity = Vector2.ClampMagnitude((next - body.position) / step, tuning.lineMaxSpeed);
        if (Mathf.Abs(body.linearVelocity.x) > 2f) movement.Face(Mathf.Sign(body.linearVelocity.x));
    }

    private void LetGo()
    {
        Finish(LaunchVelocity);
    }

    private void Finish(Vector2 velocity)
    {
        Stop();
        movement.Release(this, velocity);
    }

    public bool TryStop()
    {
        Stop();
        return true;
    }

    public void Stop()
    {
        if (!IsOnLine) return;

        IsOnLine = false;
        lastSource = held.source;
        regrabTime = Time.time + RegrabTime;
        held = default;
        Released?.Invoke();
    }

    // Yang paling searah dengan tombol arah, lalu yang paling dekat.
    private Target FindTarget()
    {
        Vector2 aim = KindlerInput.Aim;

        // Hanya kiri atau kanan: sedikit ke atas, supaya pelita di atas kepala tetap terpilih sambil berlari.
        if (aim.x != 0f && aim.y == 0f) aim = new Vector2(aim.x, 0.6f).normalized;
        Target best = default;
        float bestScore = float.PositiveInfinity;

        foreach (WickAnchor anchor in WickAnchor.All)
        {
            if (anchor.IsLit) Consider(anchor, Vector2.zero, 0f);
        }

        foreach (Ember ember in Ember.Active)
        {
            if (!ember.IsFlying) Consider(ember, Vector2.zero, 1.5f);
        }

        foreach (Enemy enemy in Enemy.All)
        {
            if (enemy.IsLight && !enemy.IsDefeated) Consider(enemy, Vector2.zero, 2f);
        }

        foreach (Fuse line in Fuse.All)
        {
            if (line.IsReady) Consider(line, line.ClosestPoint(body.position, out _) - (Vector2)line.transform.position, 0.5f);
        }

        return best;

        // penalty: kalau sama dekatnya, pelita didahulukan daripada bara dan musuh.
        void Consider(Component source, Vector2 offset, float penalty)
        {
            if (source == lastSource && Time.time < regrabTime) return; // baru saja dilepas

            var target = new Target { source = source, offset = offset };
            Vector2 toTarget = target.Position - body.position;
            float distance = toTarget.magnitude;
            if (distance > tuning.lineReach || distance < MinReach) return;

            // Tanpa arah: ke atas dan ke depan.
            Vector2 wanted = aim != Vector2.zero ? aim : new Vector2(movement.Facing, 1.2f).normalized;
            float match = Vector2.Dot(toTarget / distance, wanted);
            if (match < (aim != Vector2.zero ? 0.35f : -0.2f)) return;

            float score = distance + (1f - match) * 8f + penalty + (source == lastSource && !movement.IsGrounded ? 3f : 0f);
            if (score >= bestScore || IsBehindWall(target.Position)) return;

            best = target;
            bestScore = score;
        }
    }

    private bool IsBehindWall(Vector2 point)
    {
        Vector2 toPoint = point - body.position;
        foreach (RaycastHit2D hit in Physics2D.RaycastAll(body.position, toPoint.normalized, toPoint.magnitude - 0.3f, groundLayer))
        {
            if (!hit.collider.usedByEffector) return true;
        }

        return false;
    }
}
