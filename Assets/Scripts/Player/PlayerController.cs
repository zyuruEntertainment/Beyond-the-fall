using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float jumpForce = 10f;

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

    private Rigidbody2D rb;

    private bool isGrounded;
    private bool isAttacking;

    private float moveInput;
    private float animationTimer;
    private int currentFrame;

    private enum AnimationState
    {
        Idle,
        Walk,
        Jump,
        Attack
    }

    private AnimationState currentState;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        rb.freezeRotation = true;

        PlayAnimation(AnimationState.Idle);
    }

    void Update()
    {
        ReadInput();
        CheckGround();
        HandleJump();
        HandleAttack();
        HandleFacing();
        UpdateAnimation();
    }

    void ReadInput()
    {
        moveInput = 0f;

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.aKey.isPressed ||
            Keyboard.current.leftArrowKey.isPressed)
            moveInput -= 1f;

        if (Keyboard.current.dKey.isPressed ||
            Keyboard.current.rightArrowKey.isPressed)
            moveInput += 1f;
    }

    void FixedUpdate()
    {
        if (!isAttacking)
        {
            rb.linearVelocity = new Vector2(
                moveInput * moveSpeed,
                rb.linearVelocity.y
            );
        }
        else
        {
            rb.linearVelocity = new Vector2(
                0f,
                rb.linearVelocity.y
            );
        }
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
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.spaceKey.wasPressedThisFrame &&
            isGrounded &&
            !isAttacking)
        {
            rb.linearVelocity = new Vector2(
                rb.linearVelocity.x,
                jumpForce
            );

            isGrounded = false;
        }
    }

    void HandleAttack()
    {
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

        yield return new WaitForSeconds(attackDuration);

        isAttacking = false;
    }

    void HandleFacing()
    {
        if (moveInput != 0 && !isAttacking)
        {
            spriteRenderer.flipX = moveInput < 0;
        }
    }

    void UpdateAnimation()
    {
        if (isAttacking)
            return;

        if (!isGrounded)
        {
            PlayAnimation(AnimationState.Jump);
        }
        else if (Mathf.Abs(moveInput) > 0.1f)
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
}