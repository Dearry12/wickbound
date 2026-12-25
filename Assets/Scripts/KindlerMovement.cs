using System;
using UnityEngine;

[RequireComponent(typeof(KindlerWick))]
public class KindlerMovement : MonoBehaviour
{
    [Header("Lari")]
    [SerializeField] private float runSpeed = 8f;

    [Header("Lompat")]
    [SerializeField] private float jumpHeight = 3.2f;
    [SerializeField] private float gravityScale = 3f;
    [SerializeField] private float fallMultiplier = 1.6f;
    [SerializeField] private float jumpCut = 0.5f;
    [SerializeField] private float coyoteTime = 0.10f;
    [SerializeField] private float jumpBuffer = 0.12f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Dash")]
    [SerializeField] private float dashDistance = 4.5f;
    [SerializeField] private float dashUpDistance = 3.5f;
    [SerializeField] private float dashDuration = 0.18f;
    [SerializeField] private float dashCooldown = 0.15f;
    [SerializeField] private float dashBuffer = 0.10f;
    [SerializeField] private float fadingDashMultiplier = 0.75f;
    [SerializeField] private Ember emberPrefab;
    [SerializeField] private CombatTuning combat;

    [Header("Melt, Wickline, dan Fuse Ride")]
    [SerializeField] private TraversalTuning traversal;

    // Timer dianggap habis di bawah angka ini, supaya pembulatan float
    // tidak menambah satu langkah Dash.
    private const float TimerEpsilon = 0.001f;

    // Jatuh lebih pelan dari ini tidak dihitung sebagai mendarat.
    private const float MinLandingSpeed = 2f;

    // Didengarkan oleh efek dan suara.
    public event Action Jumped;
    public event Action Landed;
    public event Action Dashed;
    public event Action FlashDashed; // setelah Dashed, kalau Dash-nya tepat waktu

    private Rigidbody2D body;
    private BoxCollider2D box;
    private KindlerWick wick;
    private KindlerWeapons weapons;
    private KindlerMelt melt;
    private KindlerFuse fuse;

    // Input: diisi di Update, dipakai di FixedUpdate.
    private float moveInput;
    private bool upHeld;
    private bool downHeld;
    private bool jumpHeld;
    private float jumpBufferTimer;
    private float dashBufferTimer;

    // Keadaan gerak: hanya diubah di FixedUpdate.
    private float facing = 1f;
    private bool isJumping;
    private float coyoteTimer;
    private bool canDash = true;
    private bool isDashing;
    private float dashTimer;
    private bool owesEmber; // bara kedua yang belum ditinggalkan
    private float dashCooldownTimer;
    private Vector2 dashVelocity;
    private float dashCarry;     // kecepatan mendatar setelah Dash selesai
    private bool dashFromGround; // masih boleh melompat sesaat setelahnya
    private float knockbackTimer;
    private float plungeSpeed;
    private float plungeControl;
    private float fallSpeed;
    private IKindlerMove takenBy; // gerakan khusus yang sedang memegang kendali
    private float carrySpeed;     // kecepatan rakit yang sedang diinjak
    private float momentum;       // kecepatan mendatar yang melebihi lari, 0 kalau tidak ada

    // Dibaca oleh script lain, hanya bisa diubah dari sini.
    public float Facing => facing;
    public bool IsDashing => isDashing;
    public bool IsGrounded { get; private set; }
    public bool IsPlunging { get; private set; }
    public Vector2 Velocity => body.linearVelocity;
    public Vector2 DashDirection => dashVelocity.normalized;

    // Dipakai gerakan khusus.
    public bool IsTaken => takenBy != null;
    public bool IsMelted => melt.IsMelted;
    public bool IsFast => takenBy != null || momentum != 0f; // dibaca kamera
    public bool IsUntouchable => isDashing || melt.IsSafe || fuse.IsRiding;
    public float Gravity => Mathf.Abs(Physics2D.gravity.y) * gravityScale;
    public float FallGravity => gravityScale * fallMultiplier;
    public float JumpSpeed => SpeedForHeight(jumpHeight);

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        box = GetComponent<BoxCollider2D>();
        wick = GetComponent<KindlerWick>();
        weapons = GetComponent<KindlerWeapons>();
        melt = GetComponent<KindlerMelt>();
        fuse = GetComponent<KindlerFuse>();
    }

    private void Update()
    {
        moveInput = KindlerInput.Move;
        upHeld = KindlerInput.UpHeld;
        downHeld = KindlerInput.DownHeld;
        jumpHeld = KindlerInput.JumpHeld;

        if (!isDashing) jumpBufferTimer -= Time.deltaTime; // lompat yang ditekan selama Dash menunggu Dash selesai
        dashBufferTimer -= Time.deltaTime;

        // Batas minimum menjaga tombol tetap terbaca oleh FixedUpdate
        // walaupun buffer di Inspector diisi 0.
        float minBuffer = Time.fixedDeltaTime * 2f;
        if (KindlerInput.JumpPressed) jumpBufferTimer = Mathf.Max(jumpBuffer, minBuffer);
        if (KindlerInput.DashPressed) dashBufferTimer = Mathf.Max(dashBuffer, minBuffer);
    }

    private void FixedUpdate()
    {
        Vector2 velocity = body.linearVelocity;
        IsGrounded = TouchesGround(out Raft raft);
        if (IsGrounded) carrySpeed = raft != null ? raft.Velocity.x : 0f;
        CheckLanding(velocity.y);

        if (moveInput != 0f && takenBy == null) facing = Mathf.Sign(moveInput);

        coyoteTimer -= Time.fixedDeltaTime;
        dashCooldownTimer -= Time.fixedDeltaTime;

        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.fixedDeltaTime;
            body.gravityScale = gravityScale;
            return; // Terdorong: pemain belum bisa mengendalikan Kindler.
        }

        if (IsGrounded && velocity.y <= 0.01f)
        {
            coyoteTimer = Mathf.Max(coyoteTime, Time.fixedDeltaTime);
            canDash = true;
        }

        if (takenBy != null && !TryDashOut())
        {
            takenBy.Step(Time.fixedDeltaTime);
            return;
        }

        if (!isDashing && dashBufferTimer > 0f && canDash && dashCooldownTimer <= 0f)
        {
            // Bawah + Dash di lantai: Melt. Di udara, bawah + Strike tetap Plunge.
            if (downHeld && IsGrounded)
            {
                if (melt.CanBegin)
                {
                    dashBufferTimer = 0f;
                    melt.Begin();
                    return;
                }
            }
            else if (!downHeld || velocity.y > 0f || !IsNearGround())
            {
                StartDash();
            }
            else
            {
                dashBufferTimer = Mathf.Max(dashBufferTimer, Time.fixedDeltaTime * 2f); // sebentar lagi menapak: tunggu, lalu Melt
            }
        }

        if (isDashing)
        {
            if (dashTimer > TimerEpsilon)
            {
                if (fuse.TryCatch(dashVelocity)) return;

                dashTimer -= Time.fixedDeltaTime;
                if (owesEmber && dashTimer <= dashDuration * 0.5f)
                {
                    owesEmber = false;
                    LeaveEmber(false, true);
                }

                body.gravityScale = 0f;
                body.linearVelocity = dashVelocity;
                return; // Selama Dash, lari dan lompat tidak diproses.
            }

            isDashing = false;
            velocity.y = 0f; // Dash ke atas berhenti tepat di jaraknya.
            if (dashVelocity.x * moveInput > 0f) momentum = dashCarry;
            if (dashFromGround) coyoteTimer = Mathf.Max(coyoteTimer, coyoteTime);
        }

        if (IsPlunging && !IsGrounded)
        {
            body.linearVelocity = new Vector2(moveInput * runSpeed * plungeControl, -plungeSpeed);
            return;
        }

        IsPlunging = false;
        velocity.x = ApplyMomentum(velocity.x - carrySpeed) + carrySpeed;
        velocity.y = ApplyJump(velocity.y);
        if (!IsGrounded) ForgiveEdges(velocity);

        body.gravityScale = velocity.y < 0f ? gravityScale * fallMultiplier : gravityScale;
        body.linearVelocity = velocity;
    }

    // Lebih cepat dari lari hanya setelah Melt, Wickline, atau Fuse Ride, lalu mereda.
    private float ApplyMomentum(float currentSpeed)
    {
        float run = moveInput * runSpeed;
        if (momentum == 0f) return run;

        // Menabrak dinding menghabiskannya.
        if (Mathf.Abs(currentSpeed) < Mathf.Abs(momentum) * 0.3f)
        {
            momentum = 0f;
            return run;
        }

        bool isOpposed = moveInput * momentum < 0f;
        float drag = isOpposed ? traversal.brake
            : IsGrounded ? (moveInput == 0f ? traversal.brake : traversal.groundDrag)
            : moveInput == 0f ? traversal.airDragIdle : traversal.airDrag;
        momentum = Mathf.MoveTowards(momentum, run, drag * Time.fixedDeltaTime);

        float speed = momentum;
        if (Mathf.Approximately(momentum, run)) momentum = 0f;
        return speed;
    }

    // Dash memutus tali atau genangan, jadi gerakan-gerakan itu bisa disambung tanpa menunggu.
    private bool TryDashOut()
    {
        if (dashBufferTimer <= 0f || !canDash || dashCooldownTimer > 0f || downHeld || !takenBy.TryStop()) return false;

        takenBy = null;
        if (moveInput != 0f) facing = Mathf.Sign(moveInput); // arah yang ditekan menang atas arah ayunan
        return true;
    }

    private bool IsNearGround()
    {
        Bounds bounds = box.bounds;
        return Physics2D.BoxCast(bounds.center, new Vector2(bounds.size.x * 0.9f, bounds.size.y), 0f, Vector2.down, traversal.landingMelt, groundLayer);
    }

    // Sedikit meleset dari tepi pijakan tidak menghentikan gerakannya.
    private void ForgiveEdges(Vector2 velocity)
    {
        const float Check = 0.08f;

        if (velocity.y > 0f && !IsFree(Vector2.up * Check))
        {
            for (float slip = 0.05f; slip <= traversal.cornerSlip; slip += 0.05f)
            {
                foreach (float side in new[] { 1f, -1f })
                {
                    if (side * moveInput < 0f || !IsFree(new Vector2(side * slip, Check))) continue;
                    body.position += Vector2.right * (side * slip);
                    return;
                }
            }
        }
        else if (velocity.y <= 0f && moveInput != 0f && !IsFree(Vector2.right * (moveInput * Check)))
        {
            for (float step = 0.05f; step <= traversal.ledgeStep; step += 0.05f)
            {
                if (!IsFree(new Vector2(0f, step)) || !IsFree(new Vector2(moveInput * Check, step))) continue;
                body.position += new Vector2(moveInput * Check, step);
                return;
            }
        }
    }

    // Tempat untuk badan penuh, digeser sejauh ini. Pijakan satu arah tidak menghalangi.
    private bool IsFree(Vector2 shift)
    {
        const float Skin = 0.02f;

        Bounds bounds = box.bounds;
        foreach (Collider2D hit in Physics2D.OverlapBoxAll((Vector2)bounds.center + shift, (Vector2)bounds.size - Vector2.one * (Skin * 2f), 0f, groundLayer))
        {
            if (!hit.usedByEffector) return false;
        }

        return true;
    }

    // Sebuah gerakan khusus mengambil kendali. Dash dan yang lain berhenti.
    public void TakeOver(IKindlerMove move)
    {
        if (takenBy != null && takenBy != move) takenBy.Stop();
        takenBy = move;
        isDashing = false;
        isJumping = false;
        IsPlunging = false;
        momentum = 0f;
        fallSpeed = 0f;
    }

    public void Release(IKindlerMove move, Vector2 velocity)
    {
        if (takenBy != move) return;

        takenBy = null;
        momentum = velocity.x;
        coyoteTimer = velocity.y <= JumpSpeed * 0.9f ? coyoteTime : 0f; // masih boleh melompat sesaat setelah lepas
        body.gravityScale = gravityScale;
        body.linearVelocity = velocity;
    }

    // Tombol lompat yang baru ditekan dipakai oleh gerakan khusus.
    public bool TryUseJump()
    {
        if (jumpBufferTimer <= 0f) return false;

        jumpBufferTimer = 0f;
        Jumped?.Invoke();
        return true;
    }

    public void Face(float direction)
    {
        facing = direction;
    }

    public void Knockback(Vector2 velocity, float duration)
    {
        if (takenBy != null)
        {
            if (!takenBy.TryStop()) return; // tetap meleleh di celah, atau tetap menjadi api
            takenBy = null;
        }

        momentum = 0f;
        isDashing = false;
        isJumping = false;
        IsPlunging = false;
        knockbackTimer = duration;
        body.linearVelocity = velocity;
    }

    // Menghunjam lurus ke bawah sampai menapak, memantul, Dash, atau terkena serangan.
    public void Plunge(float speed, float control)
    {
        plungeSpeed = speed;
        plungeControl = control;
        isJumping = false;
        IsPlunging = true;
    }

    // Terlontar ke atas setinggi height unit, dan Dash udara kembali.
    public void Bounce(float height)
    {
        IsPlunging = false;
        isJumping = false;
        fallSpeed = 0f;
        body.gravityScale = gravityScale;
        body.linearVelocity = new Vector2(body.linearVelocity.x, SpeedForHeight(height));
        RestoreDash();
    }

    public void RestoreDash()
    {
        canDash = true;
    }

    public void Teleport(Vector2 position)
    {
        takenBy?.Stop();
        takenBy = null;
        momentum = 0f;
        isDashing = false;
        isJumping = false;
        IsPlunging = false;
        knockbackTimer = 0f;
        fallSpeed = 0f;
        carrySpeed = 0f;
        body.position = position;
        transform.position = position; // Langsung, supaya musuh tidak sempat melihat posisi lama.
        body.linearVelocity = Vector2.zero;
    }

    private void StartDash()
    {
        dashVelocity = upHeld
            ? Vector2.up * (dashUpDistance / dashDuration)
            : Vector2.right * (facing * dashDistance / dashDuration);

        // Dash lebih pendek saat api hampir padam.
        if (wick.Model.State == WickState.Fading) dashVelocity *= fadingDashMultiplier;

        bool isFlash = Enemy.AnyThreatens(box.bounds, combat.flashWindow);
        bool leavesEmber = wick.Model.SpendDash(isFlash);

        // Dash dari ayunan yang lebih cepat mempertahankan lajunya.
        bool isAlong = dashVelocity.x * body.linearVelocity.x > 0f;
        dashCarry = Mathf.Sign(dashVelocity.x) * Mathf.Max(traversal.dashExitSpeed, isAlong ? Mathf.Abs(body.linearVelocity.x) : 0f);
        dashFromGround = coyoteTimer > 0f && dashVelocity.x != 0f;
        momentum = 0f;
        isDashing = true;
        isJumping = false;
        IsPlunging = false;
        canDash = false;
        dashBufferTimer = 0f;
        dashTimer = dashDuration;
        dashCooldownTimer = dashDuration + dashCooldown;
        Dashed?.Invoke();

        // Bara tertinggal di titik awal, bukan di titik akhir. Twin Sparks meninggalkan satu lagi di tengah.
        bool leavesTwo = weapons.Current.leavesTwoEmbers;
        owesEmber = leavesEmber && leavesTwo;
        if (leavesEmber) LeaveEmber(isFlash, leavesTwo);

        if (!isFlash) return;

        if (CombatFeel.Instance != null) CombatFeel.Instance.PlayFlash(combat.flashSlowScale, combat.flashSlowTime);
        FlashDashed?.Invoke();
    }

    // Yang putih panas tidak pernah kecil.
    private void LeaveEmber(bool isHot, bool isSmall)
    {
        Ember ember = Instantiate(emberPrefab, body.position, Quaternion.identity);
        if (isHot) ember.MakeHot(combat.hotEmberLifetime);
        else if (isSmall) ember.MakeSmall();
    }

    private float ApplyJump(float velocityY)
    {
        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            isJumping = true;
            Jumped?.Invoke();

            return SpeedForHeight(jumpHeight);
        }

        if (isJumping && velocityY <= 0f)
        {
            isJumping = false;
        }
        else if (isJumping && !jumpHeld)
        {
            isJumping = false;
            return velocityY * jumpCut;
        }

        return velocityY;
    }

    public float SpeedForHeight(float height)
    {
        float gravity = Mathf.Abs(Physics2D.gravity.y) * gravityScale;
        return Mathf.Sqrt(2f * gravity * height);
    }

    // Mengingat kecepatan jatuh tertinggi di udara, lalu mengumumkannya sekali saat menapak.
    private void CheckLanding(float velocityY)
    {
        if (!IsGrounded)
        {
            fallSpeed = Mathf.Max(fallSpeed, -velocityY);
            return;
        }

        if (velocityY > 0.01f) return; // Menembus pijakan dari bawah.

        if (fallSpeed > MinLandingSpeed) Landed?.Invoke();
        fallSpeed = 0f;
    }

    private bool TouchesGround(out Raft raft)
    {
        Bounds bounds = box.bounds;
        var feet = new Vector2(bounds.center.x, bounds.min.y);
        var size = new Vector2(bounds.size.x * 0.9f, 0.1f);
        Collider2D ground = Physics2D.OverlapBox(feet, size, 0f, groundLayer);
        raft = ground != null ? ground.GetComponent<Raft>() : null;
        return ground != null;
    }
}