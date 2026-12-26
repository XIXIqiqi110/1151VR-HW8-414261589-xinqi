using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 玩家貓咪控制器（2D Physics，相容 Unity 6000.2.14f1）
/// - Rigidbody2D (Gravity Scale = 3, Freeze Rotation Z) + CircleCollider2D
/// - Space 鍵使用 AddForce 跳躍、左右鍵移動與 localScale.x = ±1 翻轉
/// - cat_walk1 ~ cat_walk3 走路動畫、彈性擠壓手感、粒子粉塵與合成音效
/// - 支援冰雹 / Boss 光球擊退、外星人 UFO 左右操作反轉、多血量 Boss 撞擊反彈
/// - 碰到終點旗或討伐月球 Boss 自動記錄統計並切換至 ClearScene（總結算）
/// </summary>
public class PlayerController : MonoBehaviour
{
    private Rigidbody2D rigid2D;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private InfiniteClimbManager climbManager;

    [Header("物理移動參數")]
    public float jumpForce = 13.8f;
    public float walkForce = 40.0f;
    public float maxWalkSpeed = 4.8f;

    [Header("狀態與統計紀錄（供總結算使用）")]
    public bool controlsReversed = false;
    public int jumpCount = 0;
    public int hitCount = 0;
    public int fragileStepped = 0;
    public int weatherSurvived = 0;
    public float maxAltitude = 0f;
    public float elapsedTime = 0f;

    private bool isGrounded = false;
    private bool wasGrounded = false;
    private float coyoteTimer = 0f;
    private int moveInput = 0;
    private int facingDir = 1;
    private float invulnerableTimer = 0f;
    private float spawnY = -2f;
    private float squashX = 1f;
    private float squashY = 1f;

    private Vector2 Velocity
    {
        get
        {
#if UNITY_6000_0_OR_NEWER
            return rigid2D.linearVelocity;
#else
            return rigid2D.velocity;
#endif
        }
        set
        {
#if UNITY_6000_0_OR_NEWER
            rigid2D.linearVelocity = value;
#else
            rigid2D.velocity = value;
#endif
        }
    }

    private InfiniteClimbManager GetClimbManager()
    {
        if (climbManager == null)
        {
#if UNITY_6000_0_OR_NEWER
            climbManager = FindFirstObjectByType<InfiniteClimbManager>();
#else
            climbManager = FindObjectOfType<InfiniteClimbManager>();
#endif
        }
        return climbManager;
    }

    void Start()
    {
        this.rigid2D = GetComponent<Rigidbody2D>();
        this.animator = GetComponent<Animator>();
        this.spriteRenderer = GetComponent<SpriteRenderer>();
        this.spawnY = transform.position.y;
        GetClimbManager();
    }

    void Update()
    {
        // R 鍵快速重新開始
        if (Input.GetKeyDown(KeyCode.R))
        {
            SceneManager.LoadScene("GameScene");
            return;
        }

        elapsedTime += Time.deltaTime;
        float currentAlt = Mathf.Max(0f, transform.position.y - spawnY);
        if (currentAlt > maxAltitude) maxAltitude = currentAlt;

        // 土狼時間（離開雲朵邊緣 0.1 秒內仍可起跳）
        if (isGrounded)
        {
            coyoteTimer = 0.10f;
        }
        else if (coyoteTimer > 0f)
        {
            coyoteTimer -= Time.deltaTime;
        }

        // 無敵閃爍計時
        if (invulnerableTimer > 0f)
        {
            invulnerableTimer -= Time.deltaTime;
            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                c.a = Mathf.PingPong(Time.time * 18f, 1f) > 0.5f ? 0.35f : 1f;
                spriteRenderer.color = c;
            }
        }
        else if (spriteRenderer != null && spriteRenderer.color.a < 0.99f)
        {
            Color c = spriteRenderer.color;
            c.a = 1f;
            spriteRenderer.color = c;
        }

        // Space / W / UpArrow 鍵跳躍（使用 AddForce）
        bool jumpPressed = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
        if (jumpPressed && (isGrounded || coyoteTimer > 0f))
        {
            Velocity = new Vector2(Velocity.x, 0f);
            this.rigid2D.AddForce(transform.up * this.jumpForce, ForceMode2D.Impulse);
            isGrounded = false;
            coyoteTimer = 0f;
            jumpCount++;
            squashX = 0.84f;
            squashY = 1.22f;
            ProceduralAudio.PlayJump();
            ProceduralAudio.SpawnBurst(transform.position + Vector3.down * 0.42f, new Color(1f, 1f, 1f, 0.85f), 7, 2.2f, 0.15f);
        }

        // 左右方向鍵輸入（亦支援 A / D）；外星人突發事件期間左右反轉
        moveInput = 0;
        if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) moveInput = 1;
        if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) moveInput = -1;
        if (controlsReversed) moveInput = -moveInput;

        // 角色依左右方向翻轉（localScale.x = ±1，搭配平滑起跳/落地彈性復原）
        if (moveInput != 0)
        {
            facingDir = moveInput;
        }

        squashX = Mathf.Lerp(squashX, 1f, Time.deltaTime * 12f);
        squashY = Mathf.Lerp(squashY, 1f, Time.deltaTime * 12f);
        if (Mathf.Abs(squashX - 1f) < 0.005f) squashX = 1f;
        if (Mathf.Abs(squashY - 1f) < 0.005f) squashY = 1f;
        transform.localScale = new Vector3(facingDir * squashX, squashY, 1f);

        // 依水平速度控制走路動畫播放速率（cat_walk1 ~ cat_walk3）
        float speedx = Mathf.Abs(Velocity.x);
        if (this.animator != null)
        {
            this.animator.speed = isGrounded ? (speedx / 2.0f) : Mathf.Max(0.45f, speedx / 3.0f);
        }

        // 掉落過低時：若為無盡模式且爬升超過 5m 則進入結算，否則重開
        float fallThreshold = Mathf.Max(-10f, (spawnY + maxAltitude) - 10f);
        if (transform.position.y < fallThreshold)
        {
            InfiniteClimbManager mgr = GetClimbManager();
            if (mgr != null && mgr.endlessMode && maxAltitude >= 5f)
            {
                FinishRun("無盡攀登結算");
            }
            else
            {
                SceneManager.LoadScene("GameScene");
            }
        }
    }

    void FixedUpdate()
    {
        float speedx = Mathf.Abs(Velocity.x);

        if (moveInput != 0 && speedx < this.maxWalkSpeed)
        {
            this.rigid2D.AddForce(transform.right * moveInput * this.walkForce);
        }
        else if (moveInput == 0)
        {
            float damping = isGrounded ? 0.82f : 0.96f;
            Velocity = new Vector2(Velocity.x * damping, Velocity.y);
        }

        float boundX = 4.2f;
        InfiniteClimbManager mgr = GetClimbManager();
        if (mgr != null && !mgr.endlessMode && (transform.position.y - spawnY) >= mgr.bossAltitude - 4.5f)
        {
            boundX = 7.6f;
        }

        if (transform.position.x < -boundX)
        {
            transform.position = new Vector3(-boundX, transform.position.y, transform.position.z);
            if (Velocity.x < 0) Velocity = new Vector2(0, Velocity.y);
        }
        else if (transform.position.x > boundX)
        {
            transform.position = new Vector3(boundX, transform.position.y, transform.position.z);
            if (Velocity.x > 0) Velocity = new Vector2(0, Velocity.y);
        }
    }

    /// <summary>
    /// 受到冰雹或 Boss 攻擊砸中：施加物理擊退位移、碎冰粒子與畫面震動
    /// </summary>
    public void ApplyKnockback(Vector2 impulse)
    {
        if (invulnerableTimer > 0f) return;

        hitCount++;
        invulnerableTimer = 0.7f;
        this.rigid2D.AddForce(impulse, ForceMode2D.Impulse);
        CameraController.TriggerShake(0.35f, 0.25f);
        ProceduralAudio.PlayHit();
        ProceduralAudio.SpawnBurst(transform.position, new Color(0.55f, 0.88f, 1f, 0.95f), 10, 3.2f, 0.16f);
    }

    /// <summary>
    /// 撞擊月球 Boss 後安全反彈並給予短暫無敵保護
    /// </summary>
    public void BounceOffBoss(Vector3 bossPos)
    {
        invulnerableTimer = 0.65f;
        float dir = transform.position.x >= bossPos.x ? 1f : -1f;
        Velocity = new Vector2(dir * 4.6f, 8.4f);
        isGrounded = false;
        squashX = 0.82f;
        squashY = 1.24f;
        CameraController.TriggerShake(0.32f, 0.22f);
        ProceduralAudio.PlayBossHit();
        ProceduralAudio.SpawnBurst(bossPos, new Color(1f, 0.86f, 0.35f, 0.98f), 14, 4.0f, 0.2f);
    }

    public void FinishRun(string outcomeTitle)
    {
        ProceduralAudio.PlayClear();
        PlayerPrefs.SetString("ClimbCloud_Outcome", outcomeTitle);
        PlayerPrefs.SetFloat("ClimbCloud_MaxAlt", maxAltitude);
        PlayerPrefs.SetFloat("ClimbCloud_Time", elapsedTime);
        PlayerPrefs.SetInt("ClimbCloud_Jumps", jumpCount);
        PlayerPrefs.SetInt("ClimbCloud_Hits", hitCount);
        PlayerPrefs.SetInt("ClimbCloud_Fragile", fragileStepped);
        PlayerPrefs.SetInt("ClimbCloud_Weather", weatherSurvived);
        PlayerPrefs.Save();
        SceneManager.LoadScene("ClearScene");
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        foreach (ContactPoint2D contact in collision.contacts)
        {
            if (contact.normal.y > 0.5f && Velocity.y <= 0.15f)
            {
                if (!wasGrounded)
                {
                    squashX = 1.20f;
                    squashY = 0.82f;
                    ProceduralAudio.PlayLand();
                    ProceduralAudio.SpawnBurst(transform.position + Vector3.down * 0.42f, new Color(0.95f, 0.98f, 1f, 0.7f), 4, 1.5f, 0.12f);
                }
                isGrounded = true;
                wasGrounded = true;
                return;
            }
        }
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        isGrounded = false;
        wasGrounded = false;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.name == "flag")
        {
            FinishRun("成功觸碰終點旗！");
        }
        else if (other.gameObject.name == "LunarBoss")
        {
            LunarBossController boss = other.GetComponent<LunarBossController>();
            if (boss != null)
            {
                boss.TakeHit(this);
            }
            else
            {
                FinishRun("月球 Boss 討伐成功！");
            }
        }
    }
}
