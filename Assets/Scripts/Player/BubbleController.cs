using System.Collections;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

public enum BubbleState
{
    None,
    Summoning,
    Active,
    Breaking
}

public class BubbleController : MonoBehaviour
{
    [Header("Visual")]
    public List<Sprite> appearanceSprites = new List<Sprite>();
    public float appearanceFPS = 8f;
    public Sprite activeSprite;

    [Header("Bubble Collider")]
    public Vector2 bubbleColliderSize = new Vector2(1f, 1f);
    public Vector2 bubbleColliderOffset = Vector2.zero;

    [Header("Ground Check")]
    public float bubbleGroundRadius = 0.5f;
    public float bubbleGroundCheckOffset = -0.5f;

    [Header("Movement")]
    public float bubbleMoveSpeed = 5f;
    public float bubbleAirMoveSpeed = 5f;
    public float groundAcceleration = 20f;
    public float airAcceleration = 10f;

    [Header("Ground Bounce")]
    public float groundBounceForce = 10f;
    public float groundBounceAccel = 3f;
    public float groundBounceThreshold = 0.1f;
    public float bounceLockDuration = 0.1f;

    [Header("Stomp Bounce")]
    public float stompBounceForce = 10f;

    [Header("Knockback")]
    public float knockbackForceX = 8f;
    public float knockbackForceY = 5f;
    public float knockbackDuration = 0.2f;

    private PlayerController player;
    private Rigidbody2D rb;
    private CapsuleCollider2D capsule;
    private Transform groundCheck;
    private LayerMask groundLayer;
    private TerrainDetector terrainDetector;

    private SpriteRenderer bubbleVisual;

    private BubbleState state = BubbleState.None;
    public BubbleState State => state;
    public bool IsActive => state == BubbleState.Active;

    private int monsterInteractions = 0;
    public int MonsterInteractions => monsterInteractions;

    private HashSet<Collider2D> processedMonsters = new HashSet<Collider2D>();

    private float summonTimer = 0f;

    private bool hasBouncedThisContact = false;

    private float knockbackTimer = 0f;
    private float bounceLockTimer = 0f;

    private bool isGrounded = false;

    private Vector2 originalColliderSize;
    private Vector2 originalColliderOffset;
    private float originalGroundRadius;
    private Vector3 originalGroundCheckLocalPos;
    private float originalGravity;

    public void Initialize(PlayerController pc)
    {
        player = pc;
        rb = pc.GetComponent<Rigidbody2D>();
        capsule = pc.GetComponent<CapsuleCollider2D>();
        groundCheck = pc.groundCheck;
        groundLayer = pc.groundLayer;
        terrainDetector = pc.GetComponent<TerrainDetector>();

        originalColliderSize = capsule != null ? capsule.size : Vector2.one;
        originalColliderOffset = capsule != null ? capsule.offset : Vector2.zero;
        originalGroundRadius = pc.groundRadius;
        if (groundCheck != null)
            originalGroundCheckLocalPos = groundCheck.localPosition;
        originalGravity = rb != null ? rb.gravityScale : 1f;

#if UNITY_EDITOR
        if ((appearanceSprites == null || appearanceSprites.Count == 0))
        {
            appearanceSprites = new List<Sprite>();
            Sprite s0 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprite/object/bubble/bubble0.png");
            Sprite s1 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprite/object/bubble/bubble1.png");
            Sprite s2 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprite/object/bubble/bubble2.png");
            if (s0 != null) appearanceSprites.Add(s0);
            if (s1 != null) appearanceSprites.Add(s1);
            if (s2 != null) appearanceSprites.Add(s2);
        }

        if (activeSprite == null && appearanceSprites != null && appearanceSprites.Count > 0)
            activeSprite = appearanceSprites[appearanceSprites.Count - 1];
#endif

        GameObject visualGO = new GameObject("BubbleVisual");
        visualGO.transform.SetParent(transform, false);
        visualGO.transform.localPosition = Vector3.zero;
        bubbleVisual = visualGO.AddComponent<SpriteRenderer>();
        bubbleVisual.enabled = false;
        bubbleVisual.sortingOrder = 100;
    }

    void Update()
    {
        if (state == BubbleState.Summoning)
        {
            summonTimer += Time.deltaTime;

            if (appearanceSprites != null && appearanceSprites.Count > 0)
            {
                int frame = Mathf.FloorToInt(summonTimer * appearanceFPS);
                if (frame >= appearanceSprites.Count)
                {
                    Activate();
                }
                else
                {
                    if (bubbleVisual != null && appearanceSprites[frame] != null)
                        bubbleVisual.sprite = appearanceSprites[frame];
                }
            }
            else
            {
                Activate();
            }
        }
    }

    public void StartSummon()
    {
        if (state != BubbleState.None)
            return;

        state = BubbleState.Summoning;
        summonTimer = 0f;
        summonFrame = 0;

        if (bubbleVisual != null)
        {
            bubbleVisual.enabled = true;
            if (appearanceSprites != null && appearanceSprites.Count > 0)
                bubbleVisual.sprite = appearanceSprites[0];
        }
    }

    private void Activate()
    {
        state = BubbleState.Active;

        if (bubbleVisual != null)
        {
            if (activeSprite != null)
                bubbleVisual.sprite = activeSprite;
            else if (appearanceSprites != null && appearanceSprites.Count > 0)
                bubbleVisual.sprite = appearanceSprites[appearanceSprites.Count - 1];

            bubbleVisual.enabled = true;
        }

        if (capsule != null)
        {
            capsule.size = bubbleColliderSize;
            capsule.offset = bubbleColliderOffset;
        }

        if (groundCheck != null)
            groundCheck.localPosition = new Vector3(0f, bubbleGroundCheckOffset, groundCheck.localPosition.z);

        if (player != null)
            player.groundRadius = bubbleGroundRadius;

        if (terrainDetector != null)
            terrainDetector.target = transform;

        monsterInteractions = 0;
        processedMonsters.Clear();
        hasBouncedThisContact = false;
        knockbackTimer = 0f;
        bounceLockTimer = 0f;
    }

    public void HandleMovement()
    {
        if (state != BubbleState.Active || rb == null || player == null)
            return;

        bool inWater = terrainDetector != null && terrainDetector.IsInWater;

        if (inWater)
        {
            if (rb.gravityScale != 0f)
                rb.gravityScale = 0f;

            if (rb.linearVelocity.y != 0f)
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
        }
        else
        {
            if (rb.gravityScale != originalGravity)
                rb.gravityScale = originalGravity;
        }

        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.fixedDeltaTime;
            return;
        }

        CheckGround();

        float input = player.MoveInput;

        if (bubbleVisual != null && input != 0f)
            bubbleVisual.flipX = input < 0f;

        float dt = Time.fixedDeltaTime;

        if (isGrounded)
        {
            if (bounceLockTimer > 0f)
            {
                bounceLockTimer -= dt;

                float vx = rb.linearVelocity.x + input * groundAcceleration * dt;
                float maxSpeed = bubbleMoveSpeed * 1.5f;
                vx = Mathf.Clamp(vx, -maxSpeed, maxSpeed);
                rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
            }
            else
            {
                float targetSpeed = input * bubbleMoveSpeed;
                float vx = Mathf.MoveTowards(rb.linearVelocity.x, targetSpeed, groundAcceleration * dt);
                rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
            }
        }
        else
        {
            if (input != 0f)
            {
                float targetSpeed = input * (inWater ? bubbleAirMoveSpeed : bubbleMoveSpeed);
                float vx = Mathf.MoveTowards(rb.linearVelocity.x, targetSpeed, airAcceleration * dt);
                rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
            }
        }

        if (inWater && rb.linearVelocity.y != 0f)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
    }

    private void CheckGround()
    {
        if (groundCheck == null)
            return;

        isGrounded = Physics2D.OverlapCircle(
            groundCheck.position,
            bubbleGroundRadius,
            groundLayer
        ) != null;
    }

    private bool IsGroundLayer(int layer)
    {
        return (groundLayer.value & (1 << layer)) != 0;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (state != BubbleState.Active)
            return;

        if (IsGroundLayer(collision.collider.gameObject.layer))
        {
            if (!hasBouncedThisContact && rb.linearVelocity.y < -groundBounceThreshold)
            {
                hasBouncedThisContact = true;
                bounceLockTimer = bounceLockDuration;

                float newX = rb.linearVelocity.x;
                if (player != null && player.MoveInput != 0f)
                    newX += player.MoveInput * groundBounceAccel;

                rb.linearVelocity = new Vector2(newX, groundBounceForce);
            }

            return;
        }

        if (!collision.transform.root.CompareTag("Monster"))
            return;

        Collider2D monsterCollider = collision.collider;
        if (processedMonsters.Contains(monsterCollider))
            return;

        MonsterController monster = collision.transform.root.GetComponent<MonsterController>();
        if (monster == null)
            return;

        bool stomp = false;
        if (collision.contactCount > 0)
        {
            ContactPoint2D cp = collision.GetContact(0);
            if (cp.normal.y > 0.5f)
                stomp = true;
        }

        if (!stomp)
        {
            if (transform.position.y - collision.transform.root.position.y > 0.5f)
                stomp = true;
        }

        if (stomp)
        {
            monster.Die();
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, stompBounceForce);
        }
        else
        {
            float direction = Mathf.Sign(transform.position.x - collision.transform.root.position.x);
            if (direction == 0f)
                direction = bubbleVisual != null && bubbleVisual.flipX ? -1f : 1f;

            rb.linearVelocity = new Vector2(direction * knockbackForceX, knockbackForceY);
            knockbackTimer = knockbackDuration;

            monster.ApplyKnockback(-direction);
        }

        processedMonsters.Add(monsterCollider);
        monsterInteractions++;

        if (monsterInteractions >= 3)
        {
            StartCoroutine(BreakRoutine());
        }
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        if (IsGroundLayer(collision.collider.gameObject.layer))
        {
            hasBouncedThisContact = false;
        }

        if (collision.transform.root.CompareTag("Monster"))
        {
            processedMonsters.Remove(collision.collider);
        }
    }

    private IEnumerator BreakRoutine()
    {
        if (state == BubbleState.Breaking)
            yield break;

        state = BubbleState.Breaking;

        if (bubbleVisual != null)
            bubbleVisual.enabled = false;

        if (capsule != null)
        {
            capsule.size = originalColliderSize;
            capsule.offset = originalColliderOffset;
        }

        if (groundCheck != null)
            groundCheck.localPosition = originalGroundCheckLocalPos;

        if (player != null)
            player.groundRadius = originalGroundRadius;

        if (rb != null)
            rb.gravityScale = originalGravity;

        if (terrainDetector != null)
            terrainDetector.target = null;

        monsterInteractions = 0;
        processedMonsters.Clear();
        hasBouncedThisContact = false;
        knockbackTimer = 0f;
        bounceLockTimer = 0f;

        state = BubbleState.None;

        if (player != null)
            player.OnBubbleBroken();
    }
}