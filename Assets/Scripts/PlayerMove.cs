using System.Collections;
using UnityEngine;

public class PlayerMove : MonoBehaviour
{
    public float speed = 5f;
    public float jumpForce = 7f;
    public LayerMask groundLayer;

    private Rigidbody2D rb;
    private Collider2D col;
    private Animator anim;
    private SpriteRenderer spriteRenderer;

    private float moveX;
    private bool isGrounded;
    private Vector3 originalScale;
    private bool jumpPressed;
    private bool jumpReleased;
    private bool isDead;
    private bool isTouchingWall;
    private GUIStyle deathLabelStyle;

    public bool IsDead => isDead;

    [Header("Jump Feel")]
    [Range(0f, 1f)]
    public float jumpCutMultiplier = 0.5f; // Release space early to shorten the jump
    public float fallMultiplier = 2.5f;    // Speed up falling
    public float groundCheckDistance = 0.08f;
    [Range(0.1f, 1f)]
    public float groundCheckWidthRatio = 0.9f;
    public float wallCheckDistance = 0.08f;
    public float wallSlideSpeed = 2.5f;

    [Header("Death")]
    public float fallDeathY = -10f;
    public float deathQuitDelay = 1.5f;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        anim = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        originalScale = transform.localScale;
        deathLabelStyle = new GUIStyle
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 36,
            normal = { textColor = Color.red }
        };
    }

    void Update()
    {
        if (isDead)
            return;

        moveX = 0f;
        if (Input.GetKey(KeyCode.LeftArrow))
            moveX = -1f;
        else if (Input.GetKey(KeyCode.RightArrow))
            moveX = 1f;

        if (Input.GetKeyDown(KeyCode.Space))
            jumpPressed = true;

        if (Input.GetKeyUp(KeyCode.Space))
            jumpReleased = true;

        isGrounded = CheckGrounded();
        isTouchingWall = CheckWallContact();

        anim.SetFloat("Speed", Mathf.Abs(moveX));
        anim.SetBool("IsGrounded", isGrounded);

        // Flip sprite based on movement direction.
        if (moveX > 0)
        {
            transform.localScale = new Vector3(originalScale.x, originalScale.y, originalScale.z);
        }
        else if (moveX < 0)
        {
            transform.localScale = new Vector3(-originalScale.x, originalScale.y, originalScale.z);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (isDead)
            return;

        if (other.CompareTag("Item"))
        {
            Debug.Log("Item collected!");
            Destroy(other.gameObject);
        }
    }

    void FixedUpdate()
    {
        if (isDead)
        {
            rb.velocity = Vector2.zero;
            return;
        }

        isGrounded = CheckGrounded();
        isTouchingWall = CheckWallContact();

        if (transform.position.y <= fallDeathY)
        {
            Kill();
            return;
        }

        Vector2 velocity = rb.velocity;
        velocity.x = moveX * speed;

        if (isGrounded && jumpPressed)
        {
            velocity.y = jumpForce;
        }

        // Release jump early to reduce upward speed.
        if (jumpReleased && velocity.y > 0f)
        {
            velocity.y *= jumpCutMultiplier;
        }

        // Fall faster for tighter platformer movement.
        if (velocity.y < 0f)
        {
            velocity += Vector2.up * Physics2D.gravity.y * (fallMultiplier - 1f) * Time.fixedDeltaTime;
        }

        if (!isGrounded && isTouchingWall && Mathf.Abs(moveX) > 0.01f && velocity.y > -wallSlideSpeed)
            velocity.y = -wallSlideSpeed;

        rb.velocity = velocity;

        jumpPressed = false;
        jumpReleased = false;
    }

    void OnGUI()
    {
        if (!isDead)
            return;

        Rect labelRect = new Rect(0f, Screen.height * 0.4f, Screen.width, 50f);
        GUI.Label(labelRect, "you died", deathLabelStyle);
    }

    public void Kill()
    {
        Die();
    }

    void Die()
    {
        if (isDead)
            return;

        isDead = true;
        moveX = 0f;
        jumpPressed = false;
        jumpReleased = false;
        rb.velocity = Vector2.zero;
        rb.simulated = false;

        if (anim != null)
            anim.enabled = false;

        if (spriteRenderer != null)
            spriteRenderer.color = Color.red;

        StartCoroutine(QuitAfterDelay());
    }

    IEnumerator QuitAfterDelay()
    {
        yield return new WaitForSeconds(deathQuitDelay);

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private bool CheckGrounded()
    {
        if (col == null)
            return false;

        Bounds bounds = col.bounds;
        Vector2 boxSize = new Vector2(bounds.size.x * groundCheckWidthRatio, groundCheckDistance);
        Vector2 boxCenter = new Vector2(bounds.center.x, bounds.min.y - (groundCheckDistance * 0.5f));

        return Physics2D.OverlapBox(boxCenter, boxSize, 0f, groundLayer) != null;
    }

    private bool CheckWallContact()
    {
        if (col == null || Mathf.Abs(moveX) < 0.01f)
            return false;

        Bounds bounds = col.bounds;
        Vector2 boxSize = new Vector2(wallCheckDistance, bounds.size.y * 0.8f);
        float direction = Mathf.Sign(moveX);
        Vector2 boxCenter = new Vector2(bounds.center.x + direction * (bounds.extents.x + wallCheckDistance * 0.5f), bounds.center.y);

        return Physics2D.OverlapBox(boxCenter, boxSize, 0f, groundLayer) != null;
    }
}
