using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MonsterController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 3f;
    public float stopDistance = 1f;

    [Header("Monster Knockback")]
    public float knockbackForceX = 5f;
    public float knockbackForceY = 2f;
    public float knockbackDuration = 0.2f;

    [Header("Player Detection")]
    public string playerTag = "Player";
    public string monsterTag = "Monster";

    [Header("Sprite Reference")]
    public SpriteRenderer spriteRenderer;

    [Header("Idle Animation")]
    public List<Sprite> idleSprites = new List<Sprite>();
    public float idleFPS = 5f;

    [Header("Dead Animation")]
    public List<Sprite> deadSprites = new List<Sprite>();
    public float deadFPS = 8f;

    private Rigidbody2D rb;
    private Transform player;

    private float animationTimer;
    private int currentFrame;

    private bool isDead;
    private bool isKnockedBack;

    private HashSet<Collider2D> touchingMonsters =
        new HashSet<Collider2D>();

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    void Start()
    {
        FindPlayer();

        if (idleSprites.Count > 0 && spriteRenderer != null)
            spriteRenderer.sprite = idleSprites[0];
    }

    void Update()
    {
        if (isDead)
            return;

        FindPlayer();
        HandleAnimation();
        HandleFacing();
    }

    void FixedUpdate()
    {
        if (isDead || rb == null || isKnockedBack)
            return;

        HandleMovement();
    }

    void FindPlayer()
    {
        if (player != null)
            return;

        GameObject playerObject =
            GameObject.FindGameObjectWithTag(playerTag);

        if (playerObject != null)
            player = playerObject.transform;
    }

    void HandleMovement()
    {
        if (touchingMonsters.Count > 0)
        {
            rb.linearVelocity = new Vector2(
                0f,
                rb.linearVelocity.y
            );

            return;
        }

        float direction = 0f;

        if (player != null)
        {
            float distance =
                player.position.x - transform.position.x;

            if (Mathf.Abs(distance) > stopDistance)
                direction = Mathf.Sign(distance);
        }

        rb.linearVelocity = new Vector2(
            direction * moveSpeed,
            rb.linearVelocity.y
        );
    }

    void HandleFacing()
    {
        if (player == null || spriteRenderer == null)
            return;

        float distance =
            player.position.x - transform.position.x;

        if (Mathf.Abs(distance) > 0.05f)
            spriteRenderer.flipX = distance < 0f;
    }

    void HandleAnimation()
    {
        if (spriteRenderer == null ||
            idleSprites == null ||
            idleSprites.Count == 0 ||
            idleFPS <= 0f)
            return;

        animationTimer += Time.deltaTime;

        if (animationTimer >= 1f / idleFPS)
        {
            animationTimer -= 1f / idleFPS;

            currentFrame =
                (currentFrame + 1) % idleSprites.Count;

            spriteRenderer.sprite = idleSprites[currentFrame];
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        HandleMonsterCollision(collision);
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.transform.root.CompareTag(monsterTag))
        {
            touchingMonsters.Add(collision.collider);
        }
    }

    void HandleMonsterCollision(Collision2D collision)
    {
        if (isDead)
            return;

        Transform otherRoot = collision.transform.root;

        if (!otherRoot.CompareTag(monsterTag))
            return;

        touchingMonsters.Add(collision.collider);

        MonsterController otherMonster =
            otherRoot.GetComponent<MonsterController>();

        if (otherMonster == null || otherMonster.isDead)
            return;

        // Hanya satu monster yang memulai pantulan.
        if (GetEntityId() > otherMonster.GetEntityId())
            return;

        float direction =
            Mathf.Sign(transform.position.x - otherRoot.position.x);

        if (direction == 0f)
            direction = 1f;

        ApplyKnockback(direction);

        otherMonster.ApplyKnockback(-direction);
    }

    public void ApplyKnockback(float direction)
    {
        if (isDead || isKnockedBack)
            return;

        StopAllCoroutines();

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

    void OnCollisionExit2D(Collision2D collision)
    {
        if (!collision.transform.root.CompareTag(monsterTag))
            return;

        touchingMonsters.Remove(collision.collider);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (isDead)
            return;

        if (other.CompareTag("Projectile"))
        {
            Die();
            Destroy(other.gameObject);
        }
    }

    public void Die()
    {
        if (isDead)
            return;

        isDead = true;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
        }

        foreach (Collider2D monsterCollider in
            GetComponentsInChildren<Collider2D>())
        {
            monsterCollider.enabled = false;
        }

        StopAllCoroutines();

        if (deadSprites != null && deadSprites.Count > 0)
            StartCoroutine(PlayDeadAnimation());
        else
            Destroy(gameObject);
    }

    IEnumerator PlayDeadAnimation()
    {
        if (spriteRenderer == null)
        {
            Destroy(gameObject);
            yield break;
        }

        float frameDuration =
            deadFPS > 0f ? 1f / deadFPS : 0.125f;

        for (int i = 0; i < deadSprites.Count; i++)
        {
            if (deadSprites[i] != null)
                spriteRenderer.sprite = deadSprites[i];

            yield return new WaitForSeconds(frameDuration);
        }

        Destroy(gameObject);
    }
}