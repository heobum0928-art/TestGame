using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class ZombieController : MonoBehaviour
{
    [Header("Target")]
    public PlayerMove target;

    [Header("Movement")]
    public float patrolSpeed = 1.5f;
    public float chaseSpeed = 2.5f;
    public float chaseRange = 6f;
    public float attackRange = 0.8f;
    public float patrolDistance = 2f;

    [Header("Placeholder Look")]
    public Vector2 placeholderSize = new Vector2(0.9f, 1.2f);
    public Color zombieColor = new Color(0.4f, 0.8f, 0.35f, 1f);

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Vector3 spawnPoint;
    private Vector3 originalScale;
    private bool movingRight = true;

    private static Sprite placeholderSprite;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        spawnPoint = transform.position;

        EnsurePlaceholderVisual();
        EnsureCollider();
        originalScale = transform.localScale;

        rb.gravityScale = 1f;
        rb.freezeRotation = true;
    }

    void Start()
    {
        if (target == null)
            target = FindFirstObjectByType<PlayerMove>();
    }

    void FixedUpdate()
    {
        if (target == null || target.IsDead)
        {
            Patrol();
            return;
        }

        float distanceToPlayer = Vector2.Distance(transform.position, target.transform.position);

        if (distanceToPlayer <= attackRange)
        {
            Attack();
            return;
        }

        if (distanceToPlayer <= chaseRange)
        {
            Chase();
            return;
        }

        Patrol();
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        PlayerMove player = collision.collider.GetComponent<PlayerMove>();
        if (player != null && !player.IsDead)
            player.Kill();
    }

    void Patrol()
    {
        float leftEdge = spawnPoint.x - patrolDistance;
        float rightEdge = spawnPoint.x + patrolDistance;
        float direction = movingRight ? 1f : -1f;

        if (transform.position.x >= rightEdge)
            movingRight = false;
        else if (transform.position.x <= leftEdge)
            movingRight = true;

        MoveHorizontal(direction * patrolSpeed);
    }

    void Chase()
    {
        float direction = Mathf.Sign(target.transform.position.x - transform.position.x);
        if (Mathf.Approximately(direction, 0f))
            direction = movingRight ? 1f : -1f;

        movingRight = direction > 0f;
        MoveHorizontal(direction * chaseSpeed);
    }

    void Attack()
    {
        rb.velocity = new Vector2(0f, rb.velocity.y);
        target.Kill();
    }

    void MoveHorizontal(float horizontalVelocity)
    {
        rb.velocity = new Vector2(horizontalVelocity, rb.velocity.y);

        if (horizontalVelocity > 0.01f)
            transform.localScale = new Vector3(Mathf.Abs(originalScale.x), originalScale.y, originalScale.z);
        else if (horizontalVelocity < -0.01f)
            transform.localScale = new Vector3(-Mathf.Abs(originalScale.x), originalScale.y, originalScale.z);
    }

    void EnsurePlaceholderVisual()
    {
        if (spriteRenderer == null)
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();

        if (placeholderSprite == null)
        {
            Texture2D texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            placeholderSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        }

        if (spriteRenderer.sprite == null)
            spriteRenderer.sprite = placeholderSprite;

        spriteRenderer.color = zombieColor;
        transform.localScale = new Vector3(placeholderSize.x, placeholderSize.y, 1f);
    }

    void EnsureCollider()
    {
        if (GetComponent<Collider2D>() != null)
            return;

        BoxCollider2D box = gameObject.AddComponent<BoxCollider2D>();
        box.size = Vector2.one;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, chaseRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        Gizmos.color = Color.cyan;
        Vector3 center = Application.isPlaying ? spawnPoint : transform.position;
        Vector3 size = new Vector3(patrolDistance * 2f, 0.2f, 0.2f);
        Gizmos.DrawWireCube(center, size);
    }
}
