using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 無限攀登與突發事件總管（相容 Unity 6000.2.14f1）：
/// - 動態無限生成雲朵，進入高空後啟用消失雲，進入宇宙後將雲朵轉換為隕石
/// - 週期性觸發突發事件：濃霧（以貓咪為中心的聚光視野受阻）、冰雹（頂部預警後砸中擊退與震動）、外星人 UFO（光束照射導致操作左右相反）
/// - 到達目標月球高度時生成寬廣月球表面、9 座三層跳躍平台與多血量月球 Boss
/// - 內建繁體中文即時抬頭顯示（海拔、領域、時間與事件提示）
/// </summary>
public class InfiniteClimbManager : MonoBehaviour
{
    [Header("遊戲設定")]
    public bool endlessMode = false;
    public float bossAltitude = 65f;
    public int bossMaxHp = 5;
    public bool enableDisappearingClouds = true;
    public bool enableWeatherEvents = true;

    [Header("素材參考")]
    public Sprite cloudSprite;
    public Sprite meteorSprite;
    public Sprite hailSprite;
    public Sprite moonSurfaceSprite;
    public Sprite bossSprite;
    public Sprite bossOrbSprite;
    public Sprite alienSprite;
    public Sprite alienBeamSprite;
    public Sprite groundHillsSprite;
    public Sprite fogSpotlightSprite;

    private GameObject player;
    private PlayerController playerController;
    private Camera mainCam;
    private GameObject activeAlienUfo;
    private Transform activeAlienBeam;

    private float highestSpawnY = 6.15f;
    private float lastSpawnX = 2.2f;
    private bool bossSpawned = false;

    private float eventCooldown = 9f;
    private string activeEvent = "NONE"; // NONE | FOG | HAIL | ALIEN
    private float eventTimer = 0f;
    private float hailSpawnTimer = 0f;

    private class HailTelegraph
    {
        public float worldX;
        public float timer;
    }
    private readonly List<HailTelegraph> telegraphs = new List<HailTelegraph>();

    private Texture2D solidTex;
    private GUIStyle hudStyle;
    private GUIStyle bannerStyle;
    private GUIStyle warnStyle;

    void Start()
    {
        player = GameObject.Find("cat");
        if (player != null) playerController = player.GetComponent<PlayerController>();
        mainCam = Camera.main;

        solidTex = new Texture2D(1, 1);
        solidTex.SetPixel(0, 0, Color.white);
        solidTex.Apply();

        // 若場景中尚未放置地表山丘，自動補上
        if (GameObject.Find("GroundHills") == null && groundHillsSprite != null)
        {
            GameObject hills = new GameObject("GroundHills");
            hills.transform.position = new Vector3(0f, -4.25f, 1.5f);
            hills.transform.localScale = new Vector3(1.1f, 1.1f, 1f);
            SpriteRenderer hsr = hills.AddComponent<SpriteRenderer>();
            hsr.sprite = groundHillsSprite;
            hsr.sortingOrder = -5;
        }
    }

    void Update()
    {
        if (player == null) return;

        float targetGenY = player.transform.position.y + 14f;
        while (highestSpawnY < targetGenY)
        {
            if (!endlessMode && !bossSpawned && (highestSpawnY + 2f) >= bossAltitude - 2f)
            {
                SpawnLunarBossArena(bossAltitude - 2f);
                bossSpawned = true;
                break;
            }
            if (!endlessMode && bossSpawned) break;

            SpawnNextPlatform();
        }

        if (enableWeatherEvents && !bossSpawned && player.transform.position.y > 8f)
        {
            UpdateWeatherEvents();
        }

        UpdateHailTelegraphs();
    }

    private void UpdateHailTelegraphs()
    {
        for (int i = telegraphs.Count - 1; i >= 0; i--)
        {
            telegraphs[i].timer -= Time.deltaTime;
            if (telegraphs[i].timer <= 0f)
            {
                SpawnHailAt(telegraphs[i].worldX);
                telegraphs.RemoveAt(i);
            }
        }
    }

    private void SpawnNextPlatform()
    {
        highestSpawnY += Random.Range(1.75f, 2.05f);
        float deltaX = Random.Range(1.6f, 2.5f) * (Random.value > 0.5f ? 1f : -1f);
        float nextX = Mathf.Clamp(lastSpawnX + deltaX, -3.1f, 3.1f);
        if (Mathf.Abs(nextX - lastSpawnX) < 1.1f)
        {
            nextX = lastSpawnX > 0 ? lastSpawnX - 2.1f : lastSpawnX + 2.1f;
        }
        lastSpawnX = nextX;

        float alt = highestSpawnY + 2f;
        bool isSpace = endlessMode ? (alt >= 38f) : (alt >= bossAltitude * 0.56f);
        bool isFragile = enableDisappearingClouds && (endlessMode ? (alt >= 16f) : (alt >= bossAltitude * 0.24f));

        GameObject plat = new GameObject(isSpace ? "meteor_platform" : "cloud_platform");
        plat.transform.position = new Vector3(nextX, highestSpawnY, 0f);

        SpriteRenderer sr = plat.AddComponent<SpriteRenderer>();
        sr.sprite = isSpace ? meteorSprite : cloudSprite;
        sr.sortingOrder = 0;

        Rigidbody2D rb = plat.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Static;

        BoxCollider2D col = plat.AddComponent<BoxCollider2D>();
        col.size = new Vector2(2.15f, 0.46f);
        col.offset = new Vector2(0f, -0.02f);
        col.usedByEffector = true;

        PlatformEffector2D eff = plat.AddComponent<PlatformEffector2D>();
        eff.useOneWay = true;

        if (isFragile && Random.value < 0.65f)
        {
            DisappearingPlatform dp = plat.AddComponent<DisappearingPlatform>();
            dp.disappearDelay = isSpace ? 1.5f : 1.85f;
            dp.respawnDelay = 3.2f;
        }
    }

    private void SpawnLunarBossArena(float moonY)
    {
        // 抵達月球後清除進行中的天氣事件，專注 Boss 戰
        if (activeEvent == "ALIEN")
        {
            if (playerController != null) playerController.controlsReversed = false;
            if (activeAlienUfo != null) Destroy(activeAlienUfo);
        }
        activeEvent = "NONE";
        telegraphs.Clear();

        // 寬廣月球表面大平台（橫跨 ±8.2 單位）
        GameObject moon = new GameObject("MoonSurface");
        moon.transform.position = new Vector3(0f, moonY, 0f);
        moon.transform.localScale = new Vector3(3.3f, 1.0f, 1f);

        SpriteRenderer msr = moon.AddComponent<SpriteRenderer>();
        msr.sprite = moonSurfaceSprite;
        msr.sortingOrder = 0;

        Rigidbody2D mrb = moon.AddComponent<Rigidbody2D>();
        mrb.bodyType = RigidbodyType2D.Static;

        BoxCollider2D mcol = moon.AddComponent<BoxCollider2D>();
        mcol.size = new Vector2(5.0f, 0.9f);
        mcol.usedByEffector = true;

        PlatformEffector2D meff = moon.AddComponent<PlatformEffector2D>();
        meff.useOneWay = true;

        // 9 座三層月球跳躍平台，提供寬廣閃避與多重起跳路線
        Vector2[] steps = new Vector2[]
        {
            new Vector2(-5.4f, moonY + 1.8f),
            new Vector2(0.0f, moonY + 1.8f),
            new Vector2(5.4f, moonY + 1.8f),
            new Vector2(-6.1f, moonY + 3.55f),
            new Vector2(-2.35f, moonY + 3.55f),
            new Vector2(2.35f, moonY + 3.55f),
            new Vector2(6.1f, moonY + 3.55f),
            new Vector2(-3.9f, moonY + 5.25f),
            new Vector2(3.9f, moonY + 5.25f)
        };
        foreach (Vector2 pos in steps)
        {
            GameObject rock = new GameObject("LunarStep");
            rock.transform.position = new Vector3(pos.x, pos.y, 0f);
            rock.transform.localScale = new Vector3(0.95f, 0.95f, 1f);
            SpriteRenderer rsr = rock.AddComponent<SpriteRenderer>();
            rsr.sprite = meteorSprite;
            Rigidbody2D rrb = rock.AddComponent<Rigidbody2D>();
            rrb.bodyType = RigidbodyType2D.Static;
            BoxCollider2D rcol = rock.AddComponent<BoxCollider2D>();
            rcol.size = new Vector2(2.15f, 0.46f);
            rcol.usedByEffector = true;
            PlatformEffector2D reff = rock.AddComponent<PlatformEffector2D>();
            reff.useOneWay = true;
        }

        // 多血量月球 Boss
        GameObject boss = new GameObject("LunarBoss");
        boss.transform.position = new Vector3(0f, moonY + 5.75f, 0f);

        SpriteRenderer bsr = boss.AddComponent<SpriteRenderer>();
        bsr.sprite = bossSprite;
        bsr.sortingOrder = 4;

        CircleCollider2D bcol = boss.AddComponent<CircleCollider2D>();
        bcol.isTrigger = true;
        bcol.radius = 1.05f;

        LunarBossController bc = boss.AddComponent<LunarBossController>();
        bc.orbSprite = bossOrbSprite;
        bc.maxHp = bossMaxHp;
        bc.arenaFloorY = moonY;
        ProceduralAudio.PlayWarning();
    }

    private void UpdateWeatherEvents()
    {
        if (activeEvent == "NONE")
        {
            eventCooldown -= Time.deltaTime;
            if (eventCooldown <= 0f)
            {
                float roll = Random.value;
                activeEvent = roll < 0.34f ? "FOG" : (roll < 0.67f ? "HAIL" : "ALIEN");
                eventTimer = activeEvent == "FOG" ? 6.5f : (activeEvent == "HAIL" ? 5.8f : 6.2f);
                hailSpawnTimer = 0.25f;
                eventCooldown = Random.Range(8.5f, 12.5f);

                if (activeEvent == "ALIEN")
                {
                    if (playerController != null) playerController.controlsReversed = true;
                    SpawnAlienUfo();
                    ProceduralAudio.PlayAlienBeam();
                }
                else
                {
                    ProceduralAudio.PlayWarning();
                }
            }
        }
        else
        {
            eventTimer -= Time.deltaTime;
            if (activeEvent == "HAIL")
            {
                hailSpawnTimer -= Time.deltaTime;
                if (hailSpawnTimer <= 0f)
                {
                    hailSpawnTimer = 0.62f;
                    telegraphs.Add(new HailTelegraph
                    {
                        worldX = Random.Range(-3.7f, 3.7f),
                        timer = 0.42f
                    });
                }
            }
            else if (activeEvent == "ALIEN" && activeAlienUfo != null && player != null)
            {
                Vector3 targetPos = new Vector3(
                    player.transform.position.x + Mathf.Sin(Time.time * 4.2f) * 0.65f,
                    player.transform.position.y + 3.45f,
                    0f
                );
                activeAlienUfo.transform.position = Vector3.Lerp(
                    activeAlienUfo.transform.position,
                    targetPos,
                    Time.deltaTime * 3.8f
                );

                if (activeAlienBeam != null)
                {
                    float pulse = 0.92f + Mathf.Sin(Time.time * 12f) * 0.12f;
                    activeAlienBeam.localScale = new Vector3(pulse * 1.15f, 1.35f, 1f);
                }
            }

            if (eventTimer <= 0f)
            {
                if (activeEvent == "ALIEN")
                {
                    if (playerController != null) playerController.controlsReversed = false;
                    if (activeAlienUfo != null) Destroy(activeAlienUfo);
                }
                if (playerController != null) playerController.weatherSurvived++;
                activeEvent = "NONE";
            }
        }
    }

    private void SpawnAlienUfo()
    {
        if (activeAlienUfo != null) Destroy(activeAlienUfo);
        activeAlienUfo = new GameObject("AlienUFO");
        activeAlienUfo.transform.position = new Vector3(
            player != null ? player.transform.position.x : 0f,
            (player != null ? player.transform.position.y : 0f) + 5.5f,
            0f
        );
        SpriteRenderer sr = activeAlienUfo.AddComponent<SpriteRenderer>();
        sr.sprite = alienSprite;
        sr.sortingOrder = 7;

        if (alienBeamSprite != null)
        {
            GameObject beam = new GameObject("AlienTractorBeam");
            beam.transform.SetParent(activeAlienUfo.transform, false);
            beam.transform.localPosition = new Vector3(0f, -2.05f, 0.1f);
            beam.transform.localScale = new Vector3(1.15f, 1.35f, 1f);
            SpriteRenderer bsr = beam.AddComponent<SpriteRenderer>();
            bsr.sprite = alienBeamSprite;
            bsr.sortingOrder = 4;
            activeAlienBeam = beam.transform;
        }
    }

    private void SpawnHailAt(float spawnX)
    {
        if (player == null) return;
        GameObject h = new GameObject("Hailstone");
        h.transform.position = new Vector3(spawnX, player.transform.position.y + 6.4f, 0f);

        SpriteRenderer sr = h.AddComponent<SpriteRenderer>();
        sr.sprite = hailSprite;
        sr.sortingOrder = 6;

        CircleCollider2D col = h.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.25f;

        HailProjectile hp = h.AddComponent<HailProjectile>();
        hp.velocity = new Vector2(Random.Range(-1.3f, 1.3f), -9.2f);
        hp.knockbackForce = 6.5f;
    }

    private void EnsureStyles()
    {
        if (hudStyle == null)
        {
            hudStyle = new GUIStyle(GUI.skin.label);
            hudStyle.font = ProceduralAudio.GetChineseFont(14);
            hudStyle.fontStyle = FontStyle.Bold;
            hudStyle.normal.textColor = Color.white;
        }
        if (bannerStyle == null)
        {
            bannerStyle = new GUIStyle(GUI.skin.label);
            bannerStyle.font = ProceduralAudio.GetChineseFont(15);
            bannerStyle.fontStyle = FontStyle.Bold;
            bannerStyle.alignment = TextAnchor.MiddleCenter;
            bannerStyle.normal.textColor = Color.white;
        }
        if (warnStyle == null)
        {
            warnStyle = new GUIStyle(GUI.skin.label);
            warnStyle.font = ProceduralAudio.GetChineseFont(16);
            warnStyle.fontStyle = FontStyle.Bold;
            warnStyle.alignment = TextAnchor.MiddleCenter;
            warnStyle.normal.textColor = new Color(1f, 0.92f, 0.35f, 1f);
        }
    }

    void OnGUI()
    {
        if (solidTex == null) return;
        EnsureStyles();
        if (mainCam == null) mainCam = Camera.main;

        // 1. 濃霧突發事件：以玩家貓咪為中心繪製聚光遮罩（與網頁版完全相同）
        if (activeEvent == "FOG" && player != null && mainCam != null)
        {
            Vector3 screenPos = mainCam.WorldToScreenPoint(player.transform.position);
            float guiX = screenPos.x;
            float guiY = Screen.height - screenPos.y;

            if (fogSpotlightSprite != null && fogSpotlightSprite.texture != null)
            {
                float maskSize = Mathf.Max(Screen.width, Screen.height) * 2.2f;
                GUI.DrawTexture(
                    new Rect(guiX - maskSize * 0.5f, guiY - maskSize * 0.5f, maskSize, maskSize),
                    fogSpotlightSprite.texture,
                    ScaleMode.StretchToFill,
                    true
                );
            }
            else
            {
                Color prevFog = GUI.color;
                GUI.color = new Color(0.84f, 0.89f, 0.95f, 0.64f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), solidTex);
                GUI.color = prevFog;
            }
        }

        // 2. 冰雹頂部預警標記 (!)
        if (telegraphs.Count > 0 && mainCam != null && player != null)
        {
            foreach (var tg in telegraphs)
            {
                Vector3 wp = new Vector3(tg.worldX, player.transform.position.y + 4.5f, 0f);
                Vector3 sp = mainCam.WorldToScreenPoint(wp);
                float gx = Mathf.Clamp(sp.x, 24f, Screen.width - 24f);
                Color prevW = GUI.color;
                GUI.color = new Color(0.92f, 0.22f, 0.22f, 0.88f);
                GUI.DrawTexture(new Rect(gx - 14f, 56f, 28f, 28f), solidTex);
                GUI.color = prevW;
                GUI.Label(new Rect(gx - 14f, 56f, 28f, 28f), "!", warnStyle);
            }
        }

        // 3. 外星人事件時在貓咪頭頂顯示「⇄ 左右相反」標示
        if (activeEvent == "ALIEN" && player != null && mainCam != null)
        {
            Vector3 sp = mainCam.WorldToScreenPoint(player.transform.position + Vector3.up * 0.95f);
            float gx = sp.x;
            float gy = Screen.height - sp.y;
            Color prevA = GUI.color;
            GUI.color = new Color(0.45f, 0.16f, 0.72f, 0.90f);
            GUI.DrawTexture(new Rect(gx - 54f, gy - 26f, 108f, 24f), solidTex);
            GUI.color = prevA;
            GUI.Label(new Rect(gx - 54f, gy - 26f, 108f, 24f), "⇄ 左右相反", bannerStyle);
        }

        // 4. 左上角抬頭資訊（海拔 / 領域 / 時間）
        if (playerController != null)
        {
            float alt = Mathf.Max(0f, player.transform.position.y + 2f);
            string zoneName = bossSpawned
                ? "月球競技場"
                : (alt >= (endlessMode ? 38f : bossAltitude * 0.56f) ? "宇宙深空" : (alt >= 16f ? "高空雲海" : "地表晴空"));

            Color prev = GUI.color;
            GUI.color = new Color(0.06f, 0.09f, 0.16f, 0.72f);
            GUI.DrawTexture(new Rect(14f, 14f, 224f, 64f), solidTex);
            GUI.color = prev;

            GUI.Label(new Rect(24f, 18f, 208f, 24f), $"海拔：{alt:F1} m  ·  {zoneName}", hudStyle);
            string subLine = endlessMode
                ? $"時間：{playerController.elapsedTime:F1}s  |  無盡模式"
                : $"時間：{playerController.elapsedTime:F1}s  |  目標：{bossAltitude:F0}m";
            GUI.Label(new Rect(24f, 44f, 208f, 24f), subLine, hudStyle);
        }

        // 5. 頂部突發事件提示橫幅
        if (activeEvent != "NONE")
        {
            string msg = activeEvent == "FOG"
                ? $"濃霧來襲！視野受阻 ({eventTimer:F1}s)"
                : (activeEvent == "HAIL"
                    ? $"冰雹警報！注意頂部閃避 ({eventTimer:F1}s)"
                    : $"外星人干擾！左右操作相反 ({eventTimer:F1}s)");

            Color bg = activeEvent == "FOG"
                ? new Color(0.24f, 0.34f, 0.46f, 0.90f)
                : (activeEvent == "HAIL"
                    ? new Color(0.74f, 0.18f, 0.22f, 0.90f)
                    : new Color(0.42f, 0.16f, 0.68f, 0.92f));

            float bw = 340f;
            Color prev = GUI.color;
            GUI.color = bg;
            GUI.DrawTexture(new Rect((Screen.width - bw) * 0.5f, 14f, bw, 34f), solidTex);
            GUI.color = prev;
            GUI.Label(new Rect((Screen.width - bw) * 0.5f, 14f, bw, 34f), msg, bannerStyle);
        }
    }
}
