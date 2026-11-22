using System.Collections;
using UnityEngine;

public class ProjectileAttack : MonoBehaviour
{
    [Header("Projectile Settings")]
    public Sprite projectileSprite;
    public Transform firePoint;

    [Header("Sprite Reference")]
    public SpriteRenderer spriteRenderer;

    [Header("Movement")]
    public float projectileSpeed = 10f;
    public float projectileDistance = 5f;

    [Header("Visual Settings")]
    public float projectileScale = 1f;
    public int sortingOrderOffset = 10;

    [Header("Collider Settings")]
    public Vector2 colliderSize = new Vector2(1f, 1f);
    public Vector2 colliderOffset = Vector2.zero;
    public bool isTrigger = true;

    [Header("Debug")]
    public bool showDebug = true;

    private Vector3 initialFirePointPosition;
    private bool isProjectile;

    void Awake()
    {
        if (firePoint != null)
        {
            initialFirePointPosition = firePoint.localPosition;
        }
    }

    void LateUpdate()
    {
        if (!isProjectile)
        {
            UpdateFirePoint();
        }
    }

    void UpdateFirePoint()
    {
        if (firePoint == null || spriteRenderer == null)
            return;

        float direction = spriteRenderer.flipX ? -1f : 1f;

        Vector3 position = initialFirePointPosition;

        position.x = Mathf.Abs(initialFirePointPosition.x) * direction;

        firePoint.localPosition = position;
    }

    public void Shoot()
    {
        Debug.Log("[Projectile] Shoot() dipanggil!");

        if (projectileSprite == null)
        {
            Debug.LogError("[Projectile] Sprite belum diisi!");
            return;
        }

        if (firePoint == null || spriteRenderer == null)
        {
            Debug.LogError("[Projectile] Referensi belum lengkap!");
            return;
        }

        float direction = spriteRenderer.flipX ? -1f : 1f;

        UpdateFirePoint();

        GameObject projectile = new GameObject("Projectile");

        projectile.tag = "Projectile";
        projectile.transform.position = firePoint.position;
        projectile.transform.localScale = Vector3.one * projectileScale;

        SpriteRenderer renderer =
            projectile.AddComponent<SpriteRenderer>();

        renderer.sprite = projectileSprite;

        renderer.sortingLayerID = spriteRenderer.sortingLayerID;

        renderer.sortingOrder =
            spriteRenderer.sortingOrder + sortingOrderOffset;

        renderer.flipX = direction < 0;

        BoxCollider2D boxCollider =
            projectile.AddComponent<BoxCollider2D>();

        boxCollider.size = colliderSize;
        boxCollider.offset = colliderOffset;
        boxCollider.isTrigger = isTrigger;

        Rigidbody2D rb =
            projectile.AddComponent<Rigidbody2D>();

        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        ProjectileAttack projectileScript =
            projectile.AddComponent<ProjectileAttack>();

        projectileScript.isProjectile = true;

        Debug.Log("[Projectile] Berhasil dibuat!");

        if (showDebug)
        {
            Debug.DrawRay(
                firePoint.position,
                Vector3.right * direction * projectileDistance,
                Color.red,
                2f
            );
        }

        StartCoroutine(MoveProjectile(projectile, direction));
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!isProjectile)
            return;

        if (other.CompareTag("Monster"))
        {
            Debug.Log("[Projectile] Monster terkena! Projectile dihapus!");

            Destroy(gameObject);
        }
    }

    IEnumerator MoveProjectile(GameObject projectile, float direction)
    {
        float traveledDistance = 0f;

        Debug.Log("[Projectile] Movement dimulai!");

        while (projectile != null &&
               traveledDistance < projectileDistance)
        {
            float movement = projectileSpeed * Time.deltaTime;

            projectile.transform.position +=
                Vector3.right * direction * movement;

            traveledDistance += movement;

            yield return null;
        }

        if (projectile != null)
        {
            Debug.Log("[Projectile] Jarak tercapai, projectile dihapus!");

            Destroy(projectile);
        }
    }
}