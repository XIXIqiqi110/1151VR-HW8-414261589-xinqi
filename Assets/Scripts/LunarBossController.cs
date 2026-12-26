using UnityEngine;

/// <summary>
/// 月球 Boss 控制器（相容 Unity 6000.2.14f1）：
/// - 在寬廣月球競技場上方巡航並交替發射追蹤光球與地面掃蕩波
/// - 玩家需多次跳躍撞擊 Boss（預設 5 次）即可戰勝過關
/// - 內建動態繁體中文血條 HUD 與金色目標脈動光環
/// </summary>
public class LunarBossController : MonoBehaviour
{
    public Sprite orbSprite;
    public int maxHp = 5;
    public float patrolWidth = 5.2f;
    public float patrolSpeed = 1.45f;
    public float fireInterval = 1.4f;
    public float arenaFloorY = 63f;

    private int currentHp;
    private float hurtCooldown = 0f;
    private Vector3 anchorPos;
    private float fireTimer = 0f;
    private int attackCounter = 0;
    private float phase = 0f;
    private GameObject player;
    private SpriteRenderer sr;
    private Transform auraRing;

    private Texture2D barTex;
    private GUIStyle labelStyle;

    void Start()
    {
        currentHp = maxHp;
        anchorPos = transform.position;
        player = GameObject.Find("cat");
        sr = GetComponent<SpriteRenderer>();

        barTex = new Texture2D(1, 1);
        barTex.SetPixel(0, 0, Color.white);
        barTex.Apply();

        // Boss 周圍脈動金色光環，提示玩家可跳起撞擊
        GameObject ring = new GameObject("BossAura");
        ring.transform.SetParent(transform, false);
        ring.transform.localPosition = new Vector3(0f, 0f, 0.1f);
        ring.transform.localScale = Vector3.one * 2.55f;
        SpriteRenderer ringSr = ring.AddComponent<SpriteRenderer>();
        ringSr.sprite = ProceduralAudio.GetSoftDotSprite();
        ringSr.color = new Color(1f, 0.80f, 0.25f, 0.26f);
        ringSr.sortingOrder = 3;
        auraRing = ring.transform;
    }

    void Update()
    {
        if (auraRing != null)
        {
            float pulse = 2.45f + Mathf.Sin(Time.time * 5.2f) * 0.22f;
            auraRing.localScale = Vector3.one * pulse;
        }

        if (hurtCooldown > 0f)
        {
            hurtCooldown -= Time.deltaTime;
            if (sr != null)
            {
                Color c = sr.color;
                c.a = Mathf.PingPong(Time.time * 22f, 1f) > 0.5f ? 0.35f : 1f;
                sr.color = c;
            }
        }
        else if (sr != null && sr.color.a < 0.99f)
        {
            Color c = sr.color;
            c.a = 1f;
            sr.color = c;
        }

        float speedMult = currentHp <= 2 ? 1.32f : 1f;
        phase += Time.deltaTime * patrolSpeed * speedMult;
        float offsetX = Mathf.Sin(phase) * patrolWidth;
        float offsetY = Mathf.Cos(phase * 1.4f) * 0.75f;
        transform.position = anchorPos + new Vector3(offsetX, offsetY, 0f);

        fireTimer += Time.deltaTime;
        float interval = currentHp <= 2 ? 1.15f : fireInterval;
        if (fireTimer >= interval && player != null)
        {
            fireTimer = 0f;
            attackCounter++;
            SpawnAimedOrb();
            if (attackCounter % 2 == 0)
            {
                SpawnFloorSweepOrb();
            }
        }
    }

    public void TakeHit(PlayerController pc)
    {
        if (hurtCooldown > 0f) return;

        currentHp--;
        hurtCooldown = 0.85f;
        pc.BounceOffBoss(transform.position);

        if (currentHp <= 0)
        {
            pc.FinishRun("月球 Boss 討伐成功！");
            Destroy(gameObject);
        }
    }

    private void SpawnAimedOrb()
    {
        GameObject orb = new GameObject("BossOrb");
        orb.transform.position = transform.position + Vector3.down * 0.55f;

        SpriteRenderer osr = orb.AddComponent<SpriteRenderer>();
        osr.sprite = orbSprite;
        osr.sortingOrder = 6;

        CircleCollider2D col = orb.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.25f;

        HailProjectile proj = orb.AddComponent<HailProjectile>();
        Vector2 dir = ((Vector2)(player.transform.position - orb.transform.position)).normalized;
        proj.velocity = dir * 5.6f;
        proj.knockbackForce = 6.8f;
    }

    private void SpawnFloorSweepOrb()
    {
        bool fromLeft = Random.value > 0.5f;
        GameObject orb = new GameObject("BossFloorWave");
        orb.transform.position = new Vector3(fromLeft ? -7.8f : 7.8f, arenaFloorY + 0.85f, 0f);
        orb.transform.localScale = Vector3.one * 0.92f;

        SpriteRenderer osr = orb.AddComponent<SpriteRenderer>();
        osr.sprite = orbSprite;
        osr.color = new Color(1f, 0.55f, 0.95f, 1f);
        osr.sortingOrder = 6;

        CircleCollider2D col = orb.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.24f;

        HailProjectile proj = orb.AddComponent<HailProjectile>();
        proj.velocity = new Vector2(fromLeft ? 4.8f : -4.8f, 0f);
        proj.knockbackForce = 6.2f;
        proj.lifeTime = 4.2f;
    }

    void OnGUI()
    {
        if (barTex == null) return;
        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.label);
            labelStyle.font = ProceduralAudio.GetChineseFont(15);
            labelStyle.fontStyle = FontStyle.Bold;
            labelStyle.alignment = TextAnchor.MiddleCenter;
            labelStyle.normal.textColor = Color.white;
        }

        float barW = 320f;
        float barH = 44f;
        float x = (Screen.width - barW) * 0.5f;
        float y = 14f;

        Color prev = GUI.color;
        GUI.color = new Color(0.06f, 0.09f, 0.18f, 0.86f);
        GUI.DrawTexture(new Rect(x, y, barW, barH), barTex);

        float ratio = Mathf.Clamp01((float)currentHp / Mathf.Max(1, maxHp));
        GUI.color = new Color(0.18f, 0.22f, 0.34f, 0.95f);
        GUI.DrawTexture(new Rect(x + 12f, y + 26f, barW - 24f, 10f), barTex);

        GUI.color = ratio <= 0.35f ? new Color(0.95f, 0.32f, 0.24f, 1f) : new Color(0.95f, 0.62f, 0.16f, 1f);
        GUI.DrawTexture(new Rect(x + 12f, y + 26f, (barW - 24f) * ratio, 10f), barTex);

        GUI.color = prev;
        GUI.Label(new Rect(x, y + 2f, barW, 22f), $"月球 Boss 血量：{currentHp} / {maxHp}（跳起撞擊！）", labelStyle);
    }
}
