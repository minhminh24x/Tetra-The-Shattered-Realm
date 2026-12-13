using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement & Jump")]
    public float walkSpeed = 6f;
    public float runSpeed = 8.5f;
    public float jumpForce = 14f;
    public int maxJump = 2;
    public Transform groundCheck;
    public float groundRadius = 0.15f;
    public LayerMask groundLayer;

    [Header("Platforming Feel (GDD Physics)")]
    [Tooltip("Buffer nhảy sau khi rời mép nền (0.15s theo GDD)")]
    public float coyoteTime = 0.15f;
    [Tooltip("Buffer nhấn Jump sớm trước khi chạm đất")]
    public float jumpBufferTime = 0.12f;

    [Header("Wind Dash (I-Frame Evasion)")]
    public float dashForce = 20f;
    public float dashDuration = 0.2f;
    public float dashCooldown = 1.5f;
    public int dashManaCost = 10;

    [Header("Combo (Legacy Animator Sync)")]
    public float comboResetTime = 0.6f;

    public float FacingDirection => facing;
    public bool IsGrounded => isGrounded;
    public bool IsDashing => _isDashing;
    public float DashCooldownRemaining => Mathf.Max(0f, _nextDashTime - Time.time);

    private Rigidbody2D rb;
    private Animator anim;
    private PlayerHealth health;
    private PlayerInputActions input;

    private Vector2 moveInput;
    private bool isGrounded;
    private bool isRunning;
    private int jumpCount;
    private float facing = 1f;
    private Vector3 originalScale;

    private float _coyoteTimer;
    private float _jumpBufferTimer;

    // Dash state
    private bool _isDashing;
    private float _nextDashTime;
    private float _savedGravityScale = 3.5f;

    // Environment & Status Modifiers (Water Ice / Air Wind / Slow Debuff)
    private bool _isOnSlipperySurface;
    private float _slipperySlideFactor = 0.92f;
    private Vector2 _externalWindVelocity = Vector2.zero;
    private float _speedMultiplier = 1f;
    private Coroutine _slowRoutine;

    private int attackIndex;
    private float comboTimer;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        health = GetComponent<PlayerHealth>();
        originalScale = transform.localScale;
        input = new PlayerInputActions();
        if (rb != null)
            _savedGravityScale = rb.gravityScale > 0f ? rb.gravityScale : 3.5f;
    }

    void OnEnable()
    {
        input.Player.Enable();

        input.Player.Move.performed += OnMovePerformed;
        input.Player.Move.canceled += OnMoveCanceled;
        input.Player.Run.performed += OnRunPerformed;
        input.Player.Run.canceled += OnRunCanceled;
        input.Player.Jump.performed += OnJumpPerformed;
        input.Player.Attack.performed += OnAttackPerformed;
    }

    void OnDisable()
    {
        input.Player.Move.performed -= OnMovePerformed;
        input.Player.Move.canceled -= OnMoveCanceled;
        input.Player.Run.performed -= OnRunPerformed;
        input.Player.Run.canceled -= OnRunCanceled;
        input.Player.Jump.performed -= OnJumpPerformed;
        input.Player.Attack.performed -= OnAttackPerformed;

        input.Player.Disable();
    }

    private void OnMovePerformed(InputAction.CallbackContext ctx) => moveInput = ctx.ReadValue<Vector2>();
    private void OnMoveCanceled(InputAction.CallbackContext _) => moveInput = Vector2.zero;
    private void OnRunPerformed(InputAction.CallbackContext _) => isRunning = true;
    private void OnRunCanceled(InputAction.CallbackContext _) => isRunning = false;
    private void OnJumpPerformed(InputAction.CallbackContext _) => _jumpBufferTimer = jumpBufferTime;
    private void OnAttackPerformed(InputAction.CallbackContext _) => Attack();

    void Update()
    {
        if (groundCheck != null)
        {
            isGrounded = Physics2D.OverlapCircle(
                groundCheck.position,
                groundRadius,
                groundLayer
            );
        }

        if (isGrounded)
        {
            _coyoteTimer = coyoteTime;
            jumpCount = 0;
        }
        else
        {
            _coyoteTimer -= Time.deltaTime;
        }

        if (_jumpBufferTimer > 0f)
        {
            _jumpBufferTimer -= Time.deltaTime;
            if (!_isDashing && TryExecuteJump())
            {
                _jumpBufferTimer = 0f;
            }
        }

        // Phím tắt Wind Dash (Left Ctrl hoặc K)
        if (Keyboard.current != null &&
            (Keyboard.current.leftCtrlKey.wasPressedThisFrame || Keyboard.current.kKey.wasPressedThisFrame))
        {
            TryDash();
        }

        if (!_isDashing)
            Flip();

        bool isMoving = Mathf.Abs(moveInput.x) > 0.01f;
        if (anim != null)
        {
            anim.SetBool("isMoving", isMoving);
            anim.SetBool("isRunning", isRunning && isMoving);
        }

        if (comboTimer > 0f)
            comboTimer -= Time.deltaTime;
        else
            attackIndex = 0;
    }

    void FixedUpdate()
    {
        if (rb == null || _isDashing) return;

        float baseSpeed = (isRunning ? runSpeed : walkSpeed) * _speedMultiplier;
        float targetVx = moveInput.x * baseSpeed + _externalWindVelocity.x;

        if (_isOnSlipperySurface)
        {
            // Bề mặt băng trơn trượt (Water Realm): giữ quán tính
            float blendedVx = Mathf.Lerp(targetVx, rb.linearVelocity.x, _slipperySlideFactor);
            rb.linearVelocity = new Vector2(blendedVx, rb.linearVelocity.y + _externalWindVelocity.y * Time.fixedDeltaTime);
        }
        else
        {
            rb.linearVelocity = new Vector2(targetVx, rb.linearVelocity.y + _externalWindVelocity.y * Time.fixedDeltaTime);
        }
    }

    private bool TryExecuteJump()
    {
        // Nhảy lần 1 (hỗ trợ Coyote Time)
        if (_coyoteTimer > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            jumpCount = 1;
            _coyoteTimer = 0f;
            if (anim != null) anim.SetTrigger("jump");
            return true;
        }

        // Double Jump
        if (jumpCount < maxJump)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            jumpCount++;
            if (anim != null) anim.SetTrigger("jump");
            return true;
        }

        return false;
    }

    /// <summary>
    /// Wind Dash: lướt nhanh 20f trong 0.2s, hồi chiêu 1.5s, tiêu 10 MP và miễn sát thương (I-Frame).
    /// </summary>
    public bool TryDash()
    {
        if (_isDashing || Time.time < _nextDashTime) return false;
        if (health != null && health.IsDead) return false;

        if (health != null && dashManaCost > 0 && !health.UseMana(dashManaCost))
            return false;

        StartCoroutine(DashRoutine());
        return true;
    }

    private IEnumerator DashRoutine()
    {
        _isDashing = true;
        _nextDashTime = Time.time + dashCooldown;

        if (health != null) health.SetInvincible(true);

        float prevGravity = rb.gravityScale;
        rb.gravityScale = 0f;
        float dashDir = Mathf.Abs(moveInput.x) > 0.01f ? Mathf.Sign(moveInput.x) : facing;
        rb.linearVelocity = new Vector2(dashDir * dashForce, 0f);

        yield return new WaitForSeconds(dashDuration);

        rb.gravityScale = prevGravity > 0f ? prevGravity : _savedGravityScale;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x * 0.4f, rb.linearVelocity.y);

        if (health != null) health.SetInvincible(false);
        _isDashing = false;
    }

    // === Environment & Debuff API ===
    public void SetSlippery(bool slippery, float slideFactor = 0.92f)
    {
        _isOnSlipperySurface = slippery;
        _slipperySlideFactor = Mathf.Clamp(slideFactor, 0.5f, 0.98f);
    }

    public void SetExternalWind(Vector2 windVelocity)
    {
        _externalWindVelocity = windVelocity;
    }

    public void ApplySlow(float speedMultiplier, float duration)
    {
        if (_slowRoutine != null) StopCoroutine(_slowRoutine);
        _slowRoutine = StartCoroutine(SlowRoutine(Mathf.Clamp(speedMultiplier, 0.25f, 1f), duration));
    }

    private IEnumerator SlowRoutine(float mult, float duration)
    {
        _speedMultiplier = mult;
        yield return new WaitForSeconds(duration);
        _speedMultiplier = 1f;
        _slowRoutine = null;
    }

    public void ResetMovementState()
    {
        moveInput = Vector2.zero;
        isRunning = false;
        _isDashing = false;
        _isOnSlipperySurface = false;
        _externalWindVelocity = Vector2.zero;
        _speedMultiplier = 1f;
        jumpCount = 0;
    }

    void Attack()
    {
        if (comboTimer > 0f)
            attackIndex++;
        else
            attackIndex = 1;

        attackIndex = Mathf.Clamp(attackIndex, 1, 3);

        if (anim != null)
        {
            anim.SetInteger("attackIndex", attackIndex);
            anim.SetTrigger("attack");
        }

        comboTimer = comboResetTime;
    }

    void Flip()
    {
        if (moveInput.x > 0 && facing < 0)
        {
            facing = 1f;
            transform.localScale = new Vector3(
                Mathf.Abs(originalScale.x),
                originalScale.y,
                originalScale.z
            );
        }
        else if (moveInput.x < 0 && facing > 0)
        {
            facing = -1f;
            transform.localScale = new Vector3(
                -Mathf.Abs(originalScale.x),
                originalScale.y,
                originalScale.z
            );
        }
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(groundCheck.position, groundRadius);
    }
}