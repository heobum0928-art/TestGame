using System.Collections;
using UnityEngine;

public class PlayerMove : MonoBehaviour
{
    public float speed = 5f; // 좌우로 얼마나 빨리 움직일지
    public float jumpForce = 7f;// 점프할 때 위로 얼마나 강하게 튈지
    public LayerMask groundLayer;// 뭐가 땅인지 알려주는 설정

    private Rigidbody2D rb; // 플레이어의 물리 몸체
    private Collider2D col;// 플레이어 충돌 범위
    private Animator anim;// 애니메이션 제어기
    private SpriteRenderer spriteRenderer;// 플레이어 그림을 보여주는 것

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

    // 필요한 컴포넌트와 초기값 준비
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();//움직임 담당
        col = GetComponent<Collider2D>();// 부딪힘 담당
        anim = GetComponent<Animator>(); // 애니메이션 담당
        spriteRenderer = GetComponent<SpriteRenderer>();// 그림담당
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;// 움직임을 표현할떄 조금 부드럽게 해주는 역활
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;// 충돌을 더 정확하게 검사 Discrete 대충 일반검사
        // Continuous 빠른 물체도 더 꼼꼼히 충돌 검사

        originalScale = transform.localScale;// 이건 플레이어의 원래 크기를 저장함
        deathLabelStyle = new GUIStyle// 죽었을때 화면에 띄울 You died
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 36,
            normal = {textColor = Color.red}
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

        anim.SetFloat("Speed", Mathf.Abs(moveX));//움직임 정도 확인
        anim.SetBool("IsGrounded", isGrounded);// 땅에 있는지 전달확인해서 애니메이터 전달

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

    // 2D 트리거 충돌이 발생했을때 실행되는 함수
    void OnTriggerEnter2D(Collider2D other)
    {
        if (isDead)
            return;

        if (other.CompareTag("Item"))// 플레이어가 어떤 트리거 물체에 닿았을 떄 실행되는 코드 여기서 Other는 플레이어가 닿은 상대 물체
        {
            Debug.Log("Item collected!");
            Destroy(other.gameObject);//아이템 먹기 기능
        }
    }

    //Update()가 키 입력을 읽는 곳이면,
    //FixedUpdate()는 그 입력으로 진짜 이동, 점프, 낙하를 적용하는 곳입니다.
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
        velocity.x = moveX * speed; // 좌우 이동속도를 결정

        if (isGrounded && jumpPressed)// 땅위에 있고 점프 버튼을 눌렀다면 위로 튀어 오르게
        {
            velocity.y = jumpForce;
        }

        // Release jump early to reduce upward speed.
        if (jumpReleased && velocity.y > 0f)// 플레이어가 아직 위로 올라가는 중ㅇ일때 스페이스를 떼면 위로 가는 속도를 줄임
        {
            velocity.y *= jumpCutMultiplier;
        }

        // Fall faster for tighter platformer movement.
        if (velocity.y < 0f)// 중력 법칙 떨어질때 자연스럽게 더 빨리 떨어지게
        {
            velocity += Vector2.up * Physics2D.gravity.y * (fallMultiplier - 1f) * Time.fixedDeltaTime;
        }

        // 공중에 있고, 벽에 닿아있고, 방향키를 누르고 있고, 너무 빠르게 떨어지고 있지 않으면 아래로 천천히만 미끄러지게 함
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

        //이건 잠깐 기다렸다가 게임을 종료하는 코루틴을 시작합니다.
        //즉 죽자마자 바로 꺼지는 게 아니라, 잠시 "you died"를 보여준 뒤 종료하려는 겁니다.
        StartCoroutine(QuitAfterDelay());

    }
    //이 함수는 죽은 뒤 잠깐 기다렸다가 게임을 종료하는 함수입니다.
    IEnumerator QuitAfterDelay()
    {
        yield return new WaitForSeconds(deathQuitDelay);

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // 바닥 체크용 센서, 플레이어 발밑에 얇은 박스를 두고 , 그 박스가 땅과 겹치면 바닥에 서 있다고 판단
    private bool CheckGrounded()
    {
        if (col == null)// 충돌 자체가 없으면 널 반환
            return false;

        Bounds bounds = col.bounds;// 플레이어 콜라이더의 현재 크기와 위치 정보를 가져옴 플레이어의 가로세로크기,중심 위치, 위아래 끝 위치정보포함
        Vector2 boxSize = new Vector2(bounds.size.x * groundCheckWidthRatio, groundCheckDistance);// 바닥 확인용 박스의 크기 정함
        Vector2 boxCenter = new Vector2(bounds.center.x, bounds.min.y - (groundCheckDistance * 0.5f));// 얇은 바닥을 어디에 둘지 정함 플레이어의 가로 중앙의 가장 아래쪽 거기서 살짝 더 아래로 박스를 내림
        // 즉 플레이어 발 바로 아래에 박스를 둘지를 정함

        return Physics2D.OverlapBox(boxCenter, boxSize, 0f, groundLayer) != null;
        // boxcenter 위치에 boxsize 크기의 박스를 놓고, goundLayer에 해당하는 물체와 겹치는 게 있는지 확인 있으면 true 없으면 false
    }

    private bool CheckWallContact()
    {
        if (col == null || Mathf.Abs(moveX) < 0.01f)// 충돌하는 물체가 없거나 움직임이 미비하면 종료
            return false;

        Bounds bounds = col.bounds;
        Vector2 boxSize = new Vector2(wallCheckDistance, bounds.size.y * 0.8f);// 가로는 아주 얇게 세로는 플레이어의 키 80프로
        float direction = Mathf.Sign(moveX);

        // 플레이어 중심에서 시작해서 bounds.extnents.x 마큼 가면 딱 몸의 바깥쪽 끝 거기에 wallcheckDistance*0.05 를 더해서 벽체크용 몸 바로 옆에 붙여놓는것
        Vector2 boxCenter = new Vector2(bounds.center.x + direction * (bounds.extents.x + wallCheckDistance * 0.5f), bounds.center.y);
        
        return Physics2D.OverlapBox(boxCenter, boxSize, 0f, groundLayer) != null;
    }
}

