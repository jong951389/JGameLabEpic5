using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Move")]
    [SerializeField] float moveSpeed = 12f;
    [SerializeField] float accelTimeGrounded = 0.05f;
    [SerializeField] float accelTimeAirborne = 0.15f;

    [Header("Jump / Ground Check")]
    [SerializeField] float jumpForce = 12f;
    [SerializeField] float groundCheckOffset = 0.05f;
    [SerializeField] float groundCheckRadius = 0.15f;
    [SerializeField] LayerMask groundLayer;

    [Header("Dive(박치기)")]
    [SerializeField] float diveForce = -25f;      // 아래로 줄 속도 (음수)
    [SerializeField] float diveGravityScale = 6f; // 박치기 중 중력 계수

    [Header("Input Actions")]
    [SerializeField] InputActionReference moveAction;
    [SerializeField] InputActionReference jumpAction;

    Rigidbody2D rb;
    Collider2D col;

    float moveInput;
    float velocityXSmoothing;

    bool jumpPressed;

    // 박치기 상태 관련
    public bool isDive = false;            // 현재 박치기 중인지
    bool diveUsedThisAir = false;   // 이번 공중 상태에서 박치기 이미 사용했는지
    bool wasGrounded = false;       // 이전 프레임에서 지상 상태였는지

    float normalGravityScale;       // 평소 중력 백업

    // 회전 잠금 관련
    Quaternion originalRotation;
    bool rotationLocked = false;

    // 점프 잔탄 (지상/공중 합쳐서 1회)
    bool canJump = true;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();

        normalGravityScale = rb.gravityScale;
        canJump = true;
    }

    void OnEnable()
    {
        moveAction.action.Enable();
        jumpAction.action.Enable();

        jumpAction.action.started += OnJump;
    }

    void OnDisable()
    {
        moveAction.action.Disable();
        jumpAction.action.Disable();

        jumpAction.action.started -= OnJump;
    }

    void Update()
    {
        ReadMoveInput();
    }

    void FixedUpdate()
    {
        bool grounded = IsGrounded();

        ApplyMove();
        ApplyJump();

        // 착지 순간(공중 → 지상)
        if (grounded && !wasGrounded)
        {
            // 점프 1회, 박치기 1회 다시 사용 가능
            canJump = true;
            diveUsedThisAir = false;
        }

        wasGrounded = grounded;
    }

    // ============================
    //        INPUT READ
    // ============================
    void ReadMoveInput()
    {
        Vector2 input = moveAction.action.ReadValue<Vector2>();
        moveInput = Mathf.Clamp(input.x, -1f, 1f);
    }

    // ==============
    //    MOVEMENT
    // ==============
    void ApplyMove()
    {
        float targetSpeed = moveInput * moveSpeed;
        float currentX = rb.linearVelocity.x;

        float smoothTime = IsGrounded() ? accelTimeGrounded : accelTimeAirborne;

        float newSpeedX = Mathf.SmoothDamp(
            currentX,
            targetSpeed,
            ref velocityXSmoothing,
            smoothTime
        );

        rb.linearVelocity = new Vector2(newSpeedX, rb.linearVelocity.y);

        // 좌우 반전 (회전 잠금 중이 아닐 때만)
        if (moveInput != 0 && !rotationLocked)
        {
            Vector3 s = transform.localScale;
            s.x = Mathf.Sign(moveInput) * Mathf.Abs(s.x);
            transform.localScale = s;
        }
    }

    // ==============
    //     JUMP / DIVE INPUT
    // ==============
    void OnJump(InputAction.CallbackContext ctx)
    {
        bool grounded = IsGrounded();

        // 1) 점프 잔탄이 있고, 박치기 중이 아니면 → 점프 (지상/공중 공통 1회)
        if (canJump && !isDive)
        {
            jumpPressed = true;
            canJump = false; // 잔탄 소모
            return;
        }

        // 2) 점프는 이미 썼고, 공중이고, 아직 박치기 안 썼고, 박치기 중이 아닐 때 → 박치기
        if (!grounded && !diveUsedThisAir && !isDive)
        {
            StartDive();
        }
    }

    void ApplyJump()
    {
        if (!jumpPressed)
            return;

        if (!isDive)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        }

        jumpPressed = false;
    }

    // ==============
    //     DIVE (박치기)
    // ==============
    void StartDive()
    {
        if (isDive)
            return;

        isDive = true;
        diveUsedThisAir = true;

        // 현재 회전 저장 후 잠금
        originalRotation = transform.rotation;
        rotationLocked = true;

        // 아래를 보도록 회전 (180도)
        transform.rotation = Quaternion.Euler(0, 0, 180f);

        // 강하게 아래로 떨어지게
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, diveForce);

        // 더 무겁게 떨어지도록
        rb.gravityScale = diveGravityScale;
    }

    void EndDive()
    {
        isDive = false;

        // 회전 잠금 해제 + 회전 복구
        rotationLocked = false;
        transform.rotation = originalRotation;

        // 중력 원상복구
        rb.gravityScale = normalGravityScale;
    }

    // 🔥 “땅”에 부딪혔을 때만 박치기 종료
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!isDive) return;

        if ((groundLayer.value & (1 << collision.gameObject.layer)) != 0)
        {
            EndDive();
        }
    }

    // 🔥 헬멧으로 Breakable/Monster를 부쉈을 때 호출될 함수
    public void OnHelmetHit()
    {
        // 박치기 종료 (회전/중력 복구)
        if (isDive)
        {
            EndDive();
        }

        // 점프 한 번 다시 가능하게
        canJump = true;

        // 박치기는 이번 공중 상태에서 다시 못 쓰도록 유지
        // (만약 다시 박치기 허용하고 싶으면 아래 한 줄을 지우거나 false로 바꿔)
        // diveUsedThisAir = true;
    }

    // =====================
    //   Ground 체크 (원)
    // =====================
    bool IsGrounded()
    {
        if (col == null) return false;

        Bounds bounds = col.bounds;

        // 발바닥 바로 아래 위치
        Vector2 checkPos = new Vector2(
            bounds.center.x,
            bounds.min.y - groundCheckOffset
        );

        // 자기 자신을 제외하기 위해 OverlapCircleAll 사용
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            checkPos,
            groundCheckRadius,
            groundLayer
        );

        foreach (var hit in hits)
        {
            if (hit != null && hit != col)
            {
                return true;
            }
        }

        return false;
    }

    // 회전 잠금이 걸려 있을 때 외부 코드가 회전을 건드려도 유지
    void LateUpdate()
    {
        if (rotationLocked)
        {
            transform.rotation = transform.rotation;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Collider2D c = GetComponent<Collider2D>();
        if (c == null) return;

        Bounds bounds = c.bounds;
        Vector2 checkPos = new Vector2(
            bounds.center.x,
            bounds.min.y - groundCheckOffset
        );

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(checkPos, groundCheckRadius);
    }
}
