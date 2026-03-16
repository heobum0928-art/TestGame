using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MonsterEnemy : MonoBehaviour, IDamageable
{
    private enum GroundAiState
    {
        Roam,
        Chase,
        Reposition
    }

    public enum MonsterType
    {
        FlyingEye,
        Goblin,
        Mushroom,
        Skeleton
    }

    private const float SheetFrameSize = 150f;

    private static readonly Dictionary<MonsterType, string> ResourcePaths = new Dictionary<MonsterType, string>
    {
        { MonsterType.FlyingEye, "Monsters/FlyingEye_Attack3" },
        { MonsterType.Goblin, "Monsters/Goblin_Attack3" },
        { MonsterType.Mushroom, "Monsters/Mushroom_Attack3" },
        { MonsterType.Skeleton, "Monsters/Skeleton_Attack3" },
    };

    private static readonly Dictionary<MonsterType, int> FrameCounts = new Dictionary<MonsterType, int>
    {
        { MonsterType.FlyingEye, 6 },
        { MonsterType.Goblin, 12 },
        { MonsterType.Mushroom, 11 },
        { MonsterType.Skeleton, 6 },
    };

    public MonsterType monsterType;
    public float moveSpeed = 2f;
    public float animationFps = 10f;
    public float touchDamageRange = 1.05f;
    public int touchDamage = 1;
    [Range(0f, 1f)]
    public float heartDropChance = 0.35f;
    public float detectionRange = 6f;
    public float preferredCombatRange = 0.35f;
    public float roamRadius = 2.8f;
    public float attackCooldown = 0.9f;
    public float flyingAttackRange = 1.1f;

    private MonsterWaveManager owner;
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Transform visualTransform;
    private BoxCollider2D boxCollider;
    private Health health;
    private Transform player;
    private Collider2D playerCollider;
    private float spawnY;
    private float animationTimer;
    private int frameIndex;
    private List<Sprite> frames;
    private bool isDead;
    private Vector2 colliderOffset = Vector2.zero;
    private Vector3 spawnPosition;
    private int maxHealth;
    private GroundAiState groundAiState;
    private float decisionTimer;
    private float pauseTimer;
    private float roamDirection = 1f;
    private float moveSpeedMultiplier = 1f;
    private float aiSeed;
    private int groundMask;
    private float groundAlignSpeed = 12f;
    private float attackTimer;

    public bool IsDead => isDead;

    public void Initialize(MonsterWaveManager manager, MonsterType type, Vector3 spawnPosition)
    {
        owner = manager;
        monsterType = type;
        transform.position = spawnPosition;
        this.spawnPosition = spawnPosition;
        spawnY = spawnPosition.y;
        if (type != MonsterType.FlyingEye)
            transform.position += Vector3.down * 0.35f;
        name = type.ToString();
        aiSeed = Random.Range(0f, 10f);
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb == null)
            rb = gameObject.AddComponent<Rigidbody2D>();

        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        Transform visualChild = transform.Find("Visual");
        if (visualChild == null)
        {
            GameObject visualObject = new GameObject("Visual");
            visualObject.transform.SetParent(transform, false);
            visualChild = visualObject.transform;
        }

        visualTransform = visualChild;
        spriteRenderer = visualChild.GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
            spriteRenderer = visualChild.gameObject.AddComponent<SpriteRenderer>();

        boxCollider = GetComponent<BoxCollider2D>();
        if (boxCollider == null)
            boxCollider = gameObject.AddComponent<BoxCollider2D>();

        health = GetComponent<Health>();
        if (health == null)
            health = gameObject.AddComponent<Health>();
    }

    void Start()
    {
        frames = CreateFrames(monsterType);
        if (frames.Count > 0)
            spriteRenderer.sprite = frames[0];

        ConfigureMonster();
        groundMask = 1 << LayerMask.NameToLayer("Ground");
        FindPlayer();
        StartCoroutine(InitializePosition());
    }

    void Update()
    {
        if (isDead)
            return;

        Animate();
    }

    void FixedUpdate()
    {
        if (isDead)
            return;

        if (player == null)
            FindPlayer();

        if (player == null)
            return;

        Vector3 direction = player.position - transform.position;
        attackTimer -= Time.fixedDeltaTime;

        if (monsterType == MonsterType.FlyingEye)
            UpdateFlyingAi(direction);
        else
            UpdateGroundAi(direction);

        bool isTouchingPlayer = playerCollider != null && boxCollider != null && boxCollider.bounds.Intersects(playerCollider.bounds);
        bool isFlyingCloseEnough = false;
        if (monsterType == MonsterType.FlyingEye && playerCollider != null)
        {
            Vector2 closestPoint = playerCollider.ClosestPoint(transform.position);
            isFlyingCloseEnough = Vector2.Distance(transform.position, closestPoint) <= flyingAttackRange;
        }

        bool canDamagePlayer = monsterType == MonsterType.FlyingEye
            ? (isTouchingPlayer || isFlyingCloseEnough)
            : isTouchingPlayer;
        if (canDamagePlayer && attackTimer <= 0f)
            DamagePlayer();

        if (direction.x > 0.05f)
        {
            spriteRenderer.flipX = false;
        }
        else if (direction.x < -0.05f)
        {
            spriteRenderer.flipX = true;
        }
    }

    public void TakeDamage()
    {
        TakeDamage(1);
    }

    public void TakeDamage(int amount)
    {
        if (isDead || health == null || !health.TryTakeDamage(amount))
            return;

        SimpleVfx.SpawnHitBurst(transform.position + Vector3.up * 0.55f, new Color(1f, 0.9f, 0.35f, 1f));
        SimpleAudio.PlayEnemyHit(transform.position);
        StartCoroutine(HitFlash());

        if (!health.IsDead)
            return;

        isDead = true;
        owner.NotifyEnemyKilled(this);
        TryDropHeart();
        StopAllCoroutines();
        StartCoroutine(DieEffect());
    }

    private void TryDropHeart()
    {
        if (Random.value > heartDropChance)
            return;

        int healAmount = Random.value < 0.5f ? 20 : 35;
        Vector3 dropPosition = transform.position + new Vector3(Random.Range(-0.15f, 0.15f), 0.2f, 0f);
        HeartPickup.Create(dropPosition, healAmount);
    }

    private void Animate()
    {
        if (frames == null || frames.Count == 0)
            return;

        animationTimer += Time.deltaTime;
        if (animationTimer < 1f / animationFps)
            return;

        animationTimer = 0f;
        frameIndex = (frameIndex + 1) % frames.Count;
        spriteRenderer.sprite = frames[frameIndex];
    }

    private void ConfigureMonster()
    {
        switch (monsterType)
        {
            case MonsterType.FlyingEye:
                rb.gravityScale = 0f;
                moveSpeed = 1.8f;
                boxCollider.size = new Vector2(1.5f, 1.5f);
                colliderOffset = Vector2.zero;
                maxHealth = 2;
                touchDamage = 6;
                attackCooldown = 1.2f;
                flyingAttackRange = 1.1f;
                detectionRange = 7f;
                preferredCombatRange = 1.4f;
                break;
            case MonsterType.Goblin:
                rb.gravityScale = 1f;
                moveSpeed = 2.2f;
                boxCollider.size = new Vector2(1.45f, 1.8f);
                colliderOffset = new Vector2(0f, 0.08f);
                maxHealth = 3;
                touchDamage = 14;
                detectionRange = 5.5f;
                preferredCombatRange = 0.22f;
                break;
            case MonsterType.Mushroom:
                rb.gravityScale = 1f;
                moveSpeed = 1.2f;
                boxCollider.size = new Vector2(1.3f, 1.45f);
                colliderOffset = new Vector2(0f, -0.12f);
                maxHealth = 4;
                touchDamage = 12;
                detectionRange = 4.2f;
                preferredCombatRange = 0.28f;
                break;
            default:
                rb.gravityScale = 1f;
                moveSpeed = 1.8f;
                boxCollider.size = new Vector2(1.55f, 1.95f);
                colliderOffset = new Vector2(0f, -0.18f);
                maxHealth = 5;
                touchDamage = 18;
                detectionRange = 6.2f;
                preferredCombatRange = 0.32f;
                break;
        }

        health.Configure(maxHealth, 0f, 0f);
        transform.localScale = Vector3.one;
        spriteRenderer.sortingOrder = 9;
        boxCollider.offset = colliderOffset;
        visualTransform.localPosition = GetVisualOffset(monsterType);
    }

    private IEnumerator InitializePosition()
    {
        yield return new WaitForFixedUpdate();

        if (monsterType != MonsterType.FlyingEye)
            SnapToGround(true);
    }

    private void UpdateFlyingAi(Vector3 direction)
    {
        Vector2 drift = new Vector2(Mathf.Sin(Time.time * 1.3f + aiSeed), Mathf.Cos(Time.time * 1.7f + aiSeed * 0.7f)) * 0.25f;
        Vector2 chase = direction.normalized * moveSpeed;
        rb.velocity = chase + drift;

        Vector3 position = transform.position;
        position.y = spawnY + Mathf.Sin(Time.time * 2.6f + aiSeed) * 0.45f;
        transform.position = position;
    }

    private void UpdateGroundAi(Vector3 direction)
    {
        float distanceX = player.position.x - transform.position.x;
        float absoluteDistanceX = Mathf.Abs(distanceX);

        decisionTimer -= Time.fixedDeltaTime;
        pauseTimer -= Time.fixedDeltaTime;

        if (absoluteDistanceX <= detectionRange)
        {
            if (absoluteDistanceX < preferredCombatRange * 0.75f)
                groundAiState = GroundAiState.Reposition;
            else
                groundAiState = GroundAiState.Chase;
        }
        else
        {
            groundAiState = GroundAiState.Roam;
        }

        if (decisionTimer <= 0f)
        {
            decisionTimer = Random.Range(0.45f, 1.1f);
            moveSpeedMultiplier = Random.Range(0.82f, 1.18f);

            if (groundAiState == GroundAiState.Roam)
            {
                if (Random.value < 0.35f)
                    pauseTimer = Random.Range(0.15f, 0.5f);

                if (Random.value < 0.5f)
                    roamDirection *= -1f;
            }
        }

        float horizontalVelocity = 0f;

        if (pauseTimer > 0f)
        {
            horizontalVelocity = 0f;
        }
        else if (groundAiState == GroundAiState.Chase)
        {
            horizontalVelocity = Mathf.Sign(distanceX) * moveSpeed * moveSpeedMultiplier;

            if (absoluteDistanceX < preferredCombatRange)
                horizontalVelocity *= 0.55f;
        }
        else if (groundAiState == GroundAiState.Reposition)
        {
            horizontalVelocity = -Mathf.Sign(distanceX) * moveSpeed * 0.65f;
        }
        else
        {
            float leftBound = spawnPosition.x - roamRadius;
            float rightBound = spawnPosition.x + roamRadius;

            if (transform.position.x <= leftBound)
                roamDirection = 1f;
            else if (transform.position.x >= rightBound)
                roamDirection = -1f;

            horizontalVelocity = roamDirection * moveSpeed * 0.55f;
        }

        if (IsBlockedAhead(horizontalVelocity) || IsNearEdge(horizontalVelocity))
        {
            roamDirection *= -1f;

            if (groundAiState == GroundAiState.Roam)
                horizontalVelocity = roamDirection * moveSpeed * 0.55f;
            else
                horizontalVelocity = 0f;
        }

        rb.velocity = new Vector2(horizontalVelocity, rb.velocity.y);
    }

    private void SnapToGround(bool immediate = false)
    {
        if (boxCollider == null)
            return;

        Bounds bounds = boxCollider.bounds;
        Vector2 origin = new Vector2(transform.position.x, bounds.max.y + 1.5f);
        RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, 10f, groundMask);

        if (!hit.collider)
            return;

        float bottomOffset = transform.position.y - bounds.min.y;
        float targetY = hit.point.y + bottomOffset;

        if (immediate)
            transform.position = new Vector3(transform.position.x, targetY, transform.position.z);
        else
            transform.position = Vector3.Lerp(transform.position, new Vector3(transform.position.x, targetY, transform.position.z), groundAlignSpeed * Time.fixedDeltaTime);
    }

    private bool IsBlockedAhead(float horizontalVelocity)
    {
        if (Mathf.Abs(horizontalVelocity) < 0.01f || boxCollider == null)
            return false;

        Bounds bounds = boxCollider.bounds;
        float direction = Mathf.Sign(horizontalVelocity);
        Vector2 origin = new Vector2(bounds.center.x + direction * (bounds.extents.x + 0.05f), bounds.center.y);
        RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.right * direction, 0.15f, groundMask);
        return hit.collider != null;
    }

    private bool IsNearEdge(float horizontalVelocity)
    {
        if (Mathf.Abs(horizontalVelocity) < 0.01f || boxCollider == null)
            return false;

        Bounds bounds = boxCollider.bounds;
        float direction = Mathf.Sign(horizontalVelocity);
        Vector2 origin = new Vector2(bounds.center.x + direction * (bounds.extents.x + 0.1f), bounds.min.y + 0.05f);
        RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, 0.45f, groundMask);
        return hit.collider == null;
    }

    private void FindPlayer()
    {
        PlayerMoveCombat combatPlayer = FindFirstObjectByType<PlayerMoveCombat>();
        if (combatPlayer != null)
        {
            player = combatPlayer.transform;
            playerCollider = combatPlayer.GetComponent<Collider2D>();
            if (playerCollider != null && boxCollider != null)
                Physics2D.IgnoreCollision(boxCollider, playerCollider, true);
            return;
        }

        PlayerMove basicPlayer = FindFirstObjectByType<PlayerMove>();
        if (basicPlayer != null)
        {
            player = basicPlayer.transform;
            playerCollider = basicPlayer.GetComponent<Collider2D>();
            if (playerCollider != null && boxCollider != null)
                Physics2D.IgnoreCollision(boxCollider, playerCollider, true);
        }
    }

    private void DamagePlayer()
    {
        PlayerMoveCombat combatPlayer = player != null ? player.GetComponent<PlayerMoveCombat>() : null;
        if (combatPlayer != null && !combatPlayer.IsDead)
        {
            combatPlayer.TakeDamage(touchDamage);
            attackTimer = attackCooldown;
            return;
        }

        PlayerMove basicPlayer = player != null ? player.GetComponent<PlayerMove>() : null;
        if (basicPlayer != null && !basicPlayer.IsDead)
        {
            basicPlayer.Kill();
            attackTimer = attackCooldown;
        }
    }

    private static List<Sprite> CreateFrames(MonsterType type)
    {
        Texture2D texture = Resources.Load<Texture2D>(ResourcePaths[type]);
        List<Sprite> createdFrames = new List<Sprite>();

        if (texture == null)
            return createdFrames;

        int frameCount = FrameCounts[type];
        Vector2 pivot = GetSpritePivot(type);

        for (int index = 0; index < frameCount; index++)
        {
            Rect rect = new Rect(index * SheetFrameSize, 0f, SheetFrameSize, SheetFrameSize);
            Sprite frame = Sprite.Create(texture, rect, pivot, GetPixelsPerUnit(type));
            createdFrames.Add(frame);
        }

        return createdFrames;
    }

    private static Vector2 GetSpritePivot(MonsterType type)
    {
        if (type == MonsterType.FlyingEye)
            return new Vector2(0.5f, 0.5f);

        return new Vector2(0.5f, 0.18f);
    }

    private static float GetPixelsPerUnit(MonsterType type)
    {
        switch (type)
        {
            case MonsterType.FlyingEye:
                return 38f;
            case MonsterType.Goblin:
                return 42f;
            case MonsterType.Mushroom:
                return 46f;
            default:
                return 40f;
        }
    }

    private static Vector3 GetVisualOffset(MonsterType type)
    {
        switch (type)
        {
            case MonsterType.Goblin:
                return new Vector3(0f, -1.35f, 0f);
            case MonsterType.Mushroom:
                return new Vector3(0f, -1.1f, 0f);
            case MonsterType.Skeleton:
                return new Vector3(0f, -1.35f, 0f);
            default:
                return Vector3.zero;
        }
    }

    private IEnumerator HitFlash()
    {
        Color originalColor = spriteRenderer.color;
        spriteRenderer.color = new Color(1f, 0.4f, 0.4f, 1f);
        yield return new WaitForSeconds(0.08f);

        if (!isDead && spriteRenderer != null)
            spriteRenderer.color = originalColor;
    }

    private IEnumerator DieEffect()
    {
        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.simulated = false;
        }

        if (boxCollider != null)
            boxCollider.enabled = false;

        SimpleVfx.SpawnDeathBurst(transform.position + Vector3.up * 0.45f, new Color(1f, 0.45f, 0.35f, 1f));
        SimpleAudio.PlayEnemyDeath(transform.position);

        Color startColor = spriteRenderer.color;
        Vector3 startScale = visualTransform.localScale;
        Vector3 endScale = new Vector3(startScale.x, startScale.y * 0.2f, startScale.z);

        float duration = 0.45f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            spriteRenderer.color = Color.Lerp(startColor, new Color(1f, 0.3f, 0.3f, 0f), t);
            visualTransform.localScale = Vector3.Lerp(startScale, endScale, t);
            transform.position += Vector3.down * (1.2f * Time.deltaTime);
            yield return null;
        }

        Destroy(gameObject);
    }
}
