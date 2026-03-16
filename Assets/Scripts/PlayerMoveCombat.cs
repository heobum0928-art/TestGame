using System.Collections;
using UnityEngine;

public class PlayerMoveCombat : MonoBehaviour, IDamageable
{
    [Header("Movement")]
    public float speed = 5f;//이동속도
    public float jumpForce = 8.5f;// 점프 힘
    public LayerMask groundLayer;// 지면 체크 설정

    [Header("Jump Feel")]
    [Range(0f, 1f)]
    public float jumpCutMultiplier = 0.5f;
    public float fallMultiplier = 2.5f;
    public float groundCheckDistance = 0.08f;
    [Range(0.1f, 1f)]
    public float groundCheckWidthRatio = 0.9f;
    public float wallCheckDistance = 0.08f;
    public float wallSlideSpeed = 2.5f;
    public float coyoteTime = 0.12f; //떨어진 후 점프 허용
    public float jumpBufferTime = 0.18f; // 착지 전에 누른 점프 기억
    public float groundedSnapSpeed = 0.5f;

    [Header("Combat")]
    public KeyCode attackKey = KeyCode.A;
    public KeyCode slideKey = KeyCode.LeftShift;
    public float attackDuration = 0.4f;
    public float airAttackDuration = 0.35f;
    public float slideDuration = 0.35f;
    public float slideSpeed = 9f;
    public Vector2 attackBoxSize = new Vector2(1.1f, 1f);
    public float attackBoxDistance = 0.45f;

    [Header("Health")]
    public int maxHealth = 100;
    public float invincibilityDuration = 0.8f;
    public int coinValue = 10;
    public int heartHealAmount = 25;
    public float startDamageGraceDuration = 1f;
    public float healthRegenDelay = 4f;
    public float healthRegenPerSecond = 6f;

    [Header("Death")]
    public float fallDeathY = -10f;
    public float deathQuitDelay = 1.5f;

    private Rigidbody2D rb;
    private Collider2D col;
    private Animator anim;
    private SpriteRenderer spriteRenderer;
    private Health health;

    private float moveX;
    private bool isGrounded;
    private bool jumpReleased;
    private bool attackPressed;
    private bool slidePressed;
    private bool isAttacking;
    private bool isSliding;
    private bool isDead;
    private bool usedAirAttack;
    private bool isTouchingWall;
    private float actionTimer;
    private float coyoteTimer;
    private float jumpBufferTimer;
    private Vector3 originalScale;
    private GUIStyle deathLabelStyle;
    private GUIStyle hpLabelStyle;
    private GUIStyle coinLabelStyle;
    private int coinCount;
    private Coroutine damageFlashRoutine;
    private float lastCombatTime;
    private float regenHealthBuffer;

    public bool IsDead => isDead;
    public int CurrentHealth => health != null ? health.CurrentHealth : 0;
    public int MaxHealth => health != null ? health.MaxHealth : maxHealth;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        anim = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        health = GetComponent<Health>();
        if (health == null)
            health = gameObject.AddComponent<Health>();
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        attackKey = KeyCode.A;
        maxHealth = 100;
        jumpForce = Mathf.Max(jumpForce, 8.5f);
        jumpBufferTime = Mathf.Max(jumpBufferTime, 0.18f);
        groundedSnapSpeed = Mathf.Min(groundedSnapSpeed, 0.5f);
        originalScale = transform.localScale;
        health.Configure(maxHealth, invincibilityDuration, startDamageGraceDuration);
        health.Died += HandleDeath;
        lastCombatTime = Time.time;

        deathLabelStyle = new GUIStyle
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 36,
            normal = { textColor = Color.red }
        };

        hpLabelStyle = new GUIStyle
        {
            alignment = TextAnchor.UpperLeft,
            fontSize = 24,
            normal = { textColor = Color.white }
        };

        coinLabelStyle = new GUIStyle
        {
            alignment = TextAnchor.UpperLeft,
            fontSize = 22,
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.yellow }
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
        {
            jumpBufferTimer = jumpBufferTime;
        }

        if (Input.GetKeyUp(KeyCode.Space))
            jumpReleased = true;

        if (Input.GetKeyDown(attackKey))
            attackPressed = true;

        if (Input.GetKeyDown(slideKey))
            slidePressed = true;

        //지면/ 벽 판정 갱신
        isGrounded = CheckGrounded();
        isTouchingWall = CheckWallContact();

        if (isGrounded)
        {
            usedAirAttack = false;
            coyoteTimer = coyoteTime;
        }
        else
        {
            coyoteTimer -= Time.deltaTime;
        }

        if (jumpBufferTimer > 0f)
            jumpBufferTimer -= Time.deltaTime;

        if (health != null && health.IsInvincible)
        {
            float pulse = Mathf.PingPong(Time.time * 18f, 1f);
            spriteRenderer.color = Color.Lerp(Color.white, new Color(1f, 0.18f, 0.18f, 1f), pulse);
        }

        if (!isDead && health != null && health.CurrentHealth < health.MaxHealth && Time.time - lastCombatTime >= healthRegenDelay)
        {
            regenHealthBuffer += healthRegenPerSecond * Time.deltaTime;
            int healAmount = Mathf.FloorToInt(regenHealthBuffer);
            if (healAmount > 0)
            {
                int appliedHeal = health.Heal(healAmount);
                regenHealthBuffer = appliedHeal < healAmount ? 0f : regenHealthBuffer - appliedHeal;
            }
        }
        else if (health != null && health.CurrentHealth >= health.MaxHealth)
        {
            regenHealthBuffer = 0f;
        }

        if (moveX > 0f)
            transform.localScale = new Vector3(Mathf.Abs(originalScale.x), originalScale.y, originalScale.z);
        else if (moveX < 0f)
            transform.localScale = new Vector3(-Mathf.Abs(originalScale.x), originalScale.y, originalScale.z);

        UpdateAnimator();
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

        if (!isAttacking && !isSliding)
        {
            if (attackPressed)
                StartAttack();
            else if (slidePressed && isGrounded && Mathf.Abs(moveX) > 0.01f)
                StartSlide();
        }

        Vector2 velocity = rb.velocity;
        velocity.x = moveX * speed;

        if (coyoteTimer > 0f && jumpBufferTimer > 0f && !isAttacking && !isSliding)
        {
            velocity.y = jumpForce;
            coyoteTimer = 0f;
            jumpBufferTimer = 0f;
        }

        if (isSliding)
        {
            actionTimer -= Time.fixedDeltaTime;
            velocity.x = Mathf.Sign(transform.localScale.x) * slideSpeed;
            TryDamageEnemies();

            if (actionTimer <= 0f)
                isSliding = false;
        }
        else if (isAttacking)
        {
            actionTimer -= Time.fixedDeltaTime;
            velocity.x = 0f;

            if (actionTimer <= 0f)
                isAttacking = false;
        }

        if (jumpReleased && velocity.y > 0f)
            velocity.y *= jumpCutMultiplier;

        if (velocity.y < 0f)
            velocity += Vector2.up * (Physics2D.gravity.y * (fallMultiplier - 1f) * Time.fixedDeltaTime);

        if (isGrounded && velocity.y < -0.1f)
            velocity.y = -groundedSnapSpeed;

        if (!isGrounded && isTouchingWall && Mathf.Abs(moveX) > 0.01f && velocity.y > -wallSlideSpeed)
            velocity.y = -wallSlideSpeed;

        rb.velocity = velocity;

        jumpReleased = false;
        attackPressed = false;
        slidePressed = false;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (isDead)
            return;

        if (other.CompareTag("Item"))
        {
            coinCount += coinValue;
            Destroy(other.gameObject);
            return;
        }

        HeartPickup heartPickup = other.GetComponent<HeartPickup>();
        if (heartPickup != null)
        {
            Heal(heartPickup.healAmount > 0 ? heartPickup.healAmount : heartHealAmount);
            SimpleVfx.SpawnPickupBurst(heartPickup.transform.position, new Color(1f, 0.35f, 0.45f, 1f));
            SimpleAudio.PlayHeal(heartPickup.transform.position);
            Destroy(heartPickup.gameObject);
        }
    }

    void OnGUI()
    {
        if (!isDead)
        {
            DrawHealthBar();
            GUI.Label(new Rect(20f, 54f, 220f, 32f), $"Coin {coinCount}", coinLabelStyle);
        }

        if (!isDead)
            return;

        Rect labelRect = new Rect(0f, Screen.height * 0.4f, Screen.width, 50f);
        GUI.Label(labelRect, "you died", deathLabelStyle);
    }

    public void TakeDamage(int damage)
    {
        if (isDead || health == null || !health.TryTakeDamage(damage))
            return;

        regenHealthBuffer = 0f;
        lastCombatTime = Time.time;
        SimpleVfx.SpawnHitBurst(transform.position + Vector3.up * 0.45f, new Color(1f, 0.28f, 0.2f, 1f));
        SimpleAudio.PlayPlayerHit(transform.position);
        StartDamageFlash();
    }

    public void Heal(int amount)
    {
        if (isDead || health == null || amount <= 0)
            return;

        health.Heal(amount);
        regenHealthBuffer = 0f;
    }

    public void Kill()
    {
        if (isDead)
            return;

        isDead = true;
        rb.velocity = Vector2.zero;
        rb.simulated = false;
        spriteRenderer.color = Color.white;
        if (health != null && !health.IsDead)
            health.Kill();

        if (anim != null)
            anim.SetTrigger("DieTrigger");

        StartCoroutine(QuitAfterDelay());
    }

    private void StartAttack()
    {
        if (!isGrounded)
        {
            if (usedAirAttack)
                return;

            isAttacking = true;
            isSliding = false;
            usedAirAttack = true;
            actionTimer = airAttackDuration;

            if (anim != null)
                anim.SetTrigger("AirAttackTrigger");

            lastCombatTime = Time.time;
            SimpleAudio.PlayAttack(transform.position);
            TryDamageEnemies();
            return;
        }

        isAttacking = true;
        isSliding = false;
        actionTimer = attackDuration;

        if (anim != null)
        {
            anim.SetInteger("AttackIndex", 1);
            anim.SetTrigger("AttackTrigger");
        }

        lastCombatTime = Time.time;
        SimpleAudio.PlayAttack(transform.position);
        TryDamageEnemies();
    }

    private void StartSlide()
    {
        isSliding = true;
        isAttacking = false;
        actionTimer = slideDuration;
        lastCombatTime = Time.time;
        TryDamageEnemies();
    }

    private void DrawHealthBar()
    {
        Rect backgroundRect = new Rect(20f, 20f, 240f, 22f);
        float healthRatio = health != null ? Mathf.Clamp01((float)health.CurrentHealth / health.MaxHealth) : 0f;
        Rect fillRect = new Rect(22f, 22f, 236f * healthRatio, 18f);
        Color previousColor = GUI.color;

        GUI.color = new Color(0.12f, 0.12f, 0.12f, 0.92f);
        GUI.DrawTexture(backgroundRect, Texture2D.whiteTexture);

        GUI.color = Color.Lerp(new Color(0.9f, 0.2f, 0.2f), new Color(0.2f, 0.85f, 0.35f), healthRatio);
        GUI.DrawTexture(fillRect, Texture2D.whiteTexture);

        GUI.color = Color.white;
        GUI.Label(new Rect(20f, 16f, 240f, 28f), $"HP {CurrentHealth}/{MaxHealth}", hpLabelStyle);
        GUI.color = previousColor;
    }

    private void StartDamageFlash()
    {
        if (damageFlashRoutine != null)
            StopCoroutine(damageFlashRoutine);

        damageFlashRoutine = StartCoroutine(DamageFlashRoutine());
    }

    private IEnumerator DamageFlashRoutine()
    {
        float elapsed = 0f;
        float duration = 0.3f;

        while (elapsed < duration && !isDead)
        {
            elapsed += Time.deltaTime;
            float pulse = Mathf.PingPong(elapsed * 18f, 1f);
            spriteRenderer.color = Color.Lerp(Color.white, new Color(1f, 0.18f, 0.18f, 1f), pulse);
            yield return null;
        }

        if (!isDead && (health == null || !health.IsInvincible))
            spriteRenderer.color = Color.white;

        damageFlashRoutine = null;
    }

    private void TryDamageEnemies()
    {
        Vector2 center = (Vector2)transform.position + Vector2.right * Mathf.Sign(transform.localScale.x) * attackBoxDistance;
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, attackBoxSize, 0f);

        foreach (Collider2D hit in hits)
        {
            IDamageable damageable = hit.GetComponentInParent<IDamageable>();
            if (damageable == null || damageable.IsDead || damageable == (IDamageable)this)
                continue;

            damageable.TakeDamage(1);
        }
    }

    private void HandleDeath()
    {
        Kill();
    }

    private void UpdateAnimator()
    {
        if (anim == null)
            return;

        anim.SetFloat("Speed", Mathf.Abs(moveX));
        anim.SetBool("IsGrounded", isGrounded);
        anim.SetFloat("VerticalSpeed", rb != null ? rb.velocity.y : 0f);
        anim.SetBool("IsSliding", isSliding);
        anim.SetBool("IsCrouching", false);
        anim.SetBool("IsDead", isDead);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        float facing = transform.localScale.x == 0f ? 1f : Mathf.Sign(transform.localScale.x);
        Vector2 center = (Vector2)transform.position + Vector2.right * facing * attackBoxDistance;
        Gizmos.DrawWireCube(center, attackBoxSize);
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

    // 현재 캐릭터 발밑에 작은 박스를 하나 만들어서 그 박스 안에 gorundlayer가 있으면 True를 반환
    private bool CheckGrounded()
    {
        if (col == null)
            return false;

        Bounds bounds = col.bounds; 
        Vector2 boxSize = new Vector2(bounds.size.x * groundCheckWidthRatio, groundCheckDistance);
        Vector2 boxCenter = new Vector2(bounds.center.x, bounds.min.y - (groundCheckDistance * 0.5f));

        return Physics2D.OverlapBox(boxCenter, boxSize, 0f, groundLayer) != null;
    }

    //캐릭터가 이동하려는 방향 앞에 벽이 있느지 확인하는 함수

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

    void OnDestroy()
    {
        if (health != null)
            health.Died -= HandleDeath;
    }
}
