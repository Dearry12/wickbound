using UnityEngine;
using UnityEngine.InputSystem;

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
    [SerializeField] private Ember emberPrefab;

    // Timer dianggap habis di bawah angka ini, supaya pembulatan float
    // tidak menambah satu langkah Dash.
    private const float TimerEpsilon = 0.001f;

    private Rigidbody2D body;
    private BoxCollider2D box;

    // Input: diisi di Update, dipakai di FixedUpdate.
    private float moveInput;
    private bool upHeld;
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
    private float dashCooldownTimer;
    private Vector2 dashVelocity;

    // Dibaca oleh script lain, hanya bisa diubah dari sini.
    public float Facing => facing;
    public bool IsDashing => isDashing;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        box = GetComponent<BoxCollider2D>();
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        moveInput = 0f;
        if (keyboard.aKey.isPressed) moveInput -= 1f;
        if (keyboard.dKey.isPressed) moveInput += 1f;

        upHeld = keyboard.wKey.isPressed;
        jumpHeld = keyboard.spaceKey.isPressed;

        jumpBufferTimer -= Time.deltaTime;
        dashBufferTimer -= Time.deltaTime;

        // Batas minimum menjaga tombol tetap terbaca oleh FixedUpdate
        // walaupun buffer di Inspector diisi 0.
        float minBuffer = Time.fixedDeltaTime * 2f;
        if (keyboard.spaceKey.wasPressedThisFrame) jumpBufferTimer = Mathf.Max(jumpBuffer, minBuffer);
        if (keyboard.kKey.wasPressedThisFrame) dashBufferTimer = Mathf.Max(dashBuffer, minBuffer);
    }

    private void FixedUpdate()
    {
        Vector2 velocity = body.linearVelocity;

        if (moveInput != 0f) facing = Mathf.Sign(moveInput);

        coyoteTimer -= Time.fixedDeltaTime;
        dashCooldownTimer -= Time.fixedDeltaTime;

        if (IsGrounded() && velocity.y <= 0.01f)
        {
            coyoteTimer = Mathf.Max(coyoteTime, Time.fixedDeltaTime);
            canDash = true;
        }

        if (!isDashing && dashBufferTimer > 0f && canDash && dashCooldownTimer <= 0f)
        {
            StartDash();
        }

        if (isDashing)
        {
            if (dashTimer > TimerEpsilon)
            {
                dashTimer -= Time.fixedDeltaTime;
                body.gravityScale = 0f;
                body.linearVelocity = dashVelocity;
                return; // Selama Dash, lari dan lompat tidak diproses.
            }

            isDashing = false;
            velocity.y = 0f; // Dash ke atas berhenti tepat di jaraknya.
        }

        velocity.x = moveInput * runSpeed;
        velocity.y = ApplyJump(velocity.y);

        body.gravityScale = velocity.y < 0f ? gravityScale * fallMultiplier : gravityScale;
        body.linearVelocity = velocity;
    }

    private void StartDash()
    {
        dashVelocity = upHeld
            ? Vector2.up * (dashUpDistance / dashDuration)
            : Vector2.right * (facing * dashDistance / dashDuration);

        isDashing = true;
        isJumping = false;
        canDash = false;
        dashBufferTimer = 0f;
        dashTimer = dashDuration;
        dashCooldownTimer = dashDuration + dashCooldown;

        // Bara tertinggal di titik awal, bukan di titik akhir.
        if (emberPrefab != null) Instantiate(emberPrefab, body.position, Quaternion.identity);
    }

    private float ApplyJump(float velocityY)
    {
        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            isJumping = true;

            float gravity = Mathf.Abs(Physics2D.gravity.y) * gravityScale;
            return Mathf.Sqrt(2f * gravity * jumpHeight);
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

    private bool IsGrounded()
    {
        Bounds bounds = box.bounds;
        var feet = new Vector2(bounds.center.x, bounds.min.y);
        var size = new Vector2(bounds.size.x * 0.9f, 0.1f);
        return Physics2D.OverlapBox(feet, size, 0f, groundLayer) != null;
    }
}