using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("Water Movement")]
    [SerializeField] private TerrainDetector terrainDetector;
    [SerializeField] private float waterMultiplier = 0.5f;

    private float normalGravity;
    private bool wasInWater;
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float groundAcceleration = 20f;
    public float groundDeceleration = 22f;
    public float jumpForce = 10f;

    [Header("Air Movement")]
    public float airAcceleration = 10f;
    public float airMaxSpeed = 5f;

    [Header("Monster Knockback")]
    public float knockbackForceX = 8f;
    public float knockbackForceY = 5f;
    public float knockbackDuration = 0.2f;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundRadius = 0.2f;
    public LayerMask groundLayer;

    [Header("Sprite Reference")]
    public SpriteRenderer spriteRenderer;

    [Header("Animation Lists")]
    public List<Sprite> idleSprites = new List<Sprite>();
    public List<Sprite> walkSprites = new List<Sprite>();
    public List<Sprite> jumpSprites = new List<Sprite>();
    public List<Sprite> attackSprites = new List<Sprite>();

    [Header("Animation Settings")]
    public float idleFPS = 5f;
    public float walkFPS = 10f;
    public float attackDuration = 0.3f;

    [Header("Projectile")]
    public ProjectileAttack projectileAttack;

    private Rigidbody2D rb;

    private bool isGrounded;
    private bool isAttacking;
    private bool isKnockedBack;

    private float moveInput;
    private float animationTimer;

    private int currentFrame;

    private HashSet<Collider2D> contactedMonsters =
        new HashSet<Collider2D>();

    private BubbleController bubble;

    private enum AnimationState
    {
        Idle,
        Walk,
        Jump,
        Attack
        }

    private AnimationState currentState;

    public float MoveInput => moveInput;

    public TerrainDetector TerrainDetectorRef => terrainDetector;

    public void OnBubbleBroken() { }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        normalGravity = rb.gravityScale;

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        rb.freezeRotation = true;

        if (projectileAttack != null)
            projectileAttack.spriteRenderer = spriteRenderer;

        bubble = GetComponent<BubbleController>();
        if (bubble == null)
            bubble = gameObject.AddComponent<BubbleController>();

        bubble.Initialize(this);

        PlayAnimation(AnimationState.Idle);
    }

    void Update()
    {
        ReadInput();

        if (bubble != null &&
            bubble.State == BubbleState.None &&
            Mouse.current != null &&
            Mouse.current.rightButton.wasPressedThisFrame)
        {
            bubble.StartSummon();
        }

        if (bubble == null || !bubble.IsActive)
        {
            CheckGround();

            HandleWaterPhysics();
        }

        HandleJump();

        HandleAttack();

        if (bubble == null || !bubble.IsActive)
        {
            HandleFacing();

            UpdateAnimation();
        }
    }

    void ReadInput()
    {
        moveInput = 0f;

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.aKey.isPressed ||
            Keyboard.current.leftArrowKey.isPressed)
        {
            moveInput -= 1f;
        }

        if (Keyboard.current.dKey.isPressed ||
            Keyboard.current.rightArrowKey.isPressed)
        {
            moveInput += 1f;
        }
    }

    void FixedUpdate()
    {
        if (bubble != null && bubble.IsActive)
        {
            bubble.HandleMovement();
            return;
        }

        HandleMovement();
    }

    void CheckGround()
    {
        if (groundCheck == null)
            return;

        isGrounded = Physics2D.OverlapCircle(
            groundCheck.position,
            groundRadius,
            groundLayer
        ) != null;
    }

    void HandleJump()
    {
        if (isKnockedBack || Keyboard.current == null)
            return;

        if (bubble != null && bubble.IsActive)
            return;

        bool jumpPressed = Keyboard.current.spaceKey.wasPressedThisFrame;

        bool inWater = terrainDetector != null &&
            terrainDetector.IsInWater;

        if (jumpPressed && !isAttacking)
        {
            if (isGrounded || inWater)
            {
                float jumpMultiplier = inWater
                    ? waterMultiplier
                    : 1f;

                rb.linearVelocity = new Vector2(
                    rb.linearVelocity.x,
                    jumpForce * jumpMultiplier
                );

                isGrounded = false;
            }
        }
    }

    void HandleAttack()
    {
        if (isKnockedBack)
            return;

        if (bubble != null && bubble.IsActive)
            return;

        if (Mouse.current == null)
            return;

        if (Mouse.current.leftButton.wasPressedThisFrame &&
            !isAttacking)
        {
            StartCoroutine(AttackRoutine());
        }
    }

    IEnumerator AttackRoutine()
    {
        if (attackSprites.Count == 0)
            yield break;

        isAttacking = true;

        PlayAnimation(AnimationState.Attack);

        spriteRenderer.sprite = attackSprites[0];

        if (projectileAttack != null)
        {
            projectileAttack.Shoot();
        }
        else
        {
            Debug.LogError(
                "[Player] ProjectileAttack belum dihubungkan!"
            );
        }

        yield return new WaitForSeconds(attackDuration);

        isAttacking = false;
    }

    void HandleFacing()
    {
        if (moveInput != 0 &&
            !isAttacking &&
            !isKnockedBack)
        {
            spriteRenderer.flipX = moveInput < 0;
        }
    }

    void HandleMovement()
    {
        if (isKnockedBack)
            return;

        float velocityX = rb.linearVelocity.x;

        if (isAttacking)
        {
            if (isGrounded)
            {
                velocityX = Mathf.MoveTowards(
                    velocityX,
                    0f,
                    groundDeceleration * Time.fixedDeltaTime
                );
            }

            rb.linearVelocity = new Vector2(
                velocityX,
                rb.linearVelocity.y
            );

            return;
        }

        float multiplier = terrainDetector != null &&
            terrainDetector.IsInWater
            ? waterMultiplier
            : 1f;

        if (isGrounded)
        {
            float targetSpeed = moveInput * moveSpeed * multiplier;

            float accelerationRate = (moveInput != 0f
                                      ? groundAcceleration
                                      : groundDeceleration) * multiplier;

            velocityX = Mathf.MoveTowards(
                velocityX,
                targetSpeed,
                accelerationRate * Time.fixedDeltaTime
            );
        }
        else
        {
            if (moveInput != 0f)
            {
                float targetSpeed = moveInput * airMaxSpeed * multiplier;

                velocityX = Mathf.MoveTowards(
                    velocityX,
                    targetSpeed,
                    airAcceleration * multiplier * Time.fixedDeltaTime
                );
            }
        }

        rb.linearVelocity = new Vector2(
            velocityX,
            rb.linearVelocity.y
        );
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (bubble != null && bubble.IsActive)
            return;

        if (collision.transform.root.CompareTag("Monster"))
        {
            Collider2D monsterCollider = collision.collider;

            if (contactedMonsters.Add(monsterCollider))
            {
                ApplyKnockback(collision.transform.root.position);
            }
        }
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.transform.root.CompareTag("Monster"))
        {
            contactedMonsters.Remove(collision.collider);
        }
    }

    void ApplyKnockback(Vector2 monsterPosition)
    {
        if (isKnockedBack)
            return;

        float direction = Mathf.Sign(
            transform.position.x - monsterPosition.x
        );

        if (direction == 0f)
            direction = spriteRenderer.flipX ? 1f : -1f;

        rb.linearVelocity = new Vector2(
            direction * knockbackForceX,
            knockbackForceY
        );

        StartCoroutine(KnockbackRoutine());
    }

    IEnumerator KnockbackRoutine()
    {
        isKnockedBack = true;

        yield return new WaitForSeconds(knockbackDuration);

        isKnockedBack = false;
    }

    void UpdateAnimation()
    {
        if (isAttacking)
            return;

        if (!isGrounded || isKnockedBack)
        {
            PlayAnimation(AnimationState.Jump);
        }
        else if (Mathf.Abs(rb.linearVelocity.x) > 0.1f)
        {
            PlayAnimation(AnimationState.Walk);
        }
        else
        {
            PlayAnimation(AnimationState.Idle);
        }

        if (currentState == AnimationState.Jump)
        {
            if (jumpSprites.Count > 0)
                spriteRenderer.sprite = jumpSprites[0];

            return;
        }

        float fps = currentState == AnimationState.Walk
            ? walkFPS
            : idleFPS;

        AnimateSprites(fps);
    }

    void AnimateSprites(float fps)
    {
        List<Sprite> frames = GetCurrentSprites();

        if (frames == null || frames.Count == 0 || fps <= 0f)
            return;

        animationTimer += Time.deltaTime;

        if (animationTimer >= 1f / fps)
        {
            animationTimer -= 1f / fps;

            currentFrame = (currentFrame + 1) % frames.Count;

            spriteRenderer.sprite = frames[currentFrame];
        }
    }

    List<Sprite> GetCurrentSprites()
    {
        switch (currentState)
        {
            case AnimationState.Idle:
                return idleSprites;

            case AnimationState.Walk:
                return walkSprites;

            case AnimationState.Jump:
                return jumpSprites;

            case AnimationState.Attack:
                return attackSprites;

            default:
                return idleSprites;
        }
    }

    void PlayAnimation(AnimationState state)
    {
        if (currentState == state)
            return;

        currentState = state;
        currentFrame = 0;
        animationTimer = 0f;

        List<Sprite> frames = GetCurrentSprites();

        if (frames != null && frames.Count > 0)
        {
            spriteRenderer.sprite = frames[0];
        }
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheck == null)
            return;

        Gizmos.color = Color.green;

        Gizmos.DrawWireSphere(
            groundCheck.position,
            groundRadius
        );
    }
    
    void HandleWaterPhysics()
    {
        bool inWater = terrainDetector != null &&
            terrainDetector.IsInWater;

        rb.gravityScale = inWater
            ? normalGravity * waterMultiplier
            : normalGravity;

        // Kurangi momentum sekali ketika memasuki air
        if (inWater && !wasInWater)
        {
            rb.linearVelocity *= waterMultiplier;
        }

        wasInWater = inWater;
    }
}
