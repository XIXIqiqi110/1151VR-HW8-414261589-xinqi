using UnityEngine;

/// <summary>
/// 相機控制器（相容 Unity 6000.2.14f1）：
/// - y 座標直接同步跟隨玩家上升（不製作平滑運動）
/// - 隨高度從地表晴空逐漸變暗至宇宙深空，並浮現閃爍星空與逐漸逼近的月球
/// - 進入月球 Boss 戰時平滑拉遠視野並適度水平跟隨
/// - 支援冰雹 / Boss 受擊時的畫面震動
/// </summary>
public class CameraController : MonoBehaviour
{
    private GameObject player;
    private Camera cam;
    private InfiniteClimbManager climbManager;

    private static float shakeTimer = 0f;
    private static float shakeMagnitude = 0f;

    [Header("背景高度色彩漸變")]
    public Color surfaceColor = new Color(0.36f, 0.71f, 0.93f);
    public Color twilightColor = new Color(0.10f, 0.18f, 0.40f);
    public Color spaceColor = new Color(0.02f, 0.03f, 0.08f);

    private Transform skyBackdropRoot;
    private SpriteRenderer[] starRenderers;
    private float[] starPhases;
    private SpriteRenderer moonBackdropRenderer;
    private SpriteRenderer earthGlowRenderer;

    public static void TriggerShake(float duration, float magnitude)
    {
        shakeTimer = Mathf.Max(shakeTimer, duration);
        shakeMagnitude = Mathf.Max(shakeMagnitude, magnitude);
    }

    void Start()
    {
        this.player = GameObject.Find("cat");
        this.cam = GetComponent<Camera>();
#if UNITY_6000_0_OR_NEWER
        this.climbManager = FindFirstObjectByType<InfiniteClimbManager>();
#else
        this.climbManager = FindObjectOfType<InfiniteClimbManager>();
#endif
        BuildSpaceBackdrop();
    }

    private void BuildSpaceBackdrop()
    {
        GameObject root = new GameObject("SpaceBackdrop");
        skyBackdropRoot = root.transform;
        skyBackdropRoot.SetParent(transform, false);
        skyBackdropRoot.localPosition = new Vector3(0f, 0f, 15f);

        Sprite dot = ProceduralAudio.GetSoftDotSprite();

        // 56 顆隨海拔浮現的閃爍星星
        int starCount = 56;
        starRenderers = new SpriteRenderer[starCount];
        starPhases = new float[starCount];
        System.Random rng = new System.Random(2026);
        for (int i = 0; i < starCount; i++)
        {
            GameObject s = new GameObject("Star_" + i);
            s.transform.SetParent(skyBackdropRoot, false);
            float sx = (float)(rng.NextDouble() * 24.0 - 12.0);
            float sy = (float)(rng.NextDouble() * 14.0 - 7.0);
            float scale = (float)(0.06 + rng.NextDouble() * 0.12);
            s.transform.localPosition = new Vector3(sx, sy, 0f);
            s.transform.localScale = Vector3.one * scale;

            SpriteRenderer sr = s.AddComponent<SpriteRenderer>();
            sr.sprite = dot;
            sr.sortingOrder = -20;
            sr.color = new Color(0.95f, 0.97f, 1f, 0f);
            starRenderers[i] = sr;
            starPhases[i] = (float)(rng.NextDouble() * Mathf.PI * 2.0);
        }

        // 右上方高懸且隨高度逼近的發光月球背景
        GameObject moonObj = new GameObject("DistantMoon");
        moonObj.transform.SetParent(skyBackdropRoot, false);
        moonObj.transform.localPosition = new Vector3(4.2f, 3.1f, -0.5f);
        moonObj.transform.localScale = Vector3.one * 2.6f;
        moonBackdropRenderer = moonObj.AddComponent<SpriteRenderer>();
        moonBackdropRenderer.sprite = dot;
        moonBackdropRenderer.sortingOrder = -18;
        moonBackdropRenderer.color = new Color(0.98f, 0.96f, 0.86f, 0f);

        // 下方遠離地表的地球大氣藍光弧
        GameObject earthGlow = new GameObject("EarthHorizonGlow");
        earthGlow.transform.SetParent(skyBackdropRoot, false);
        earthGlow.transform.localPosition = new Vector3(0f, -6.2f, -0.4f);
        earthGlow.transform.localScale = new Vector3(22f, 4.5f, 1f);
        earthGlowRenderer = earthGlow.AddComponent<SpriteRenderer>();
        earthGlowRenderer.sprite = dot;
        earthGlowRenderer.sortingOrder = -19;
        earthGlowRenderer.color = new Color(0.24f, 0.58f, 0.95f, 0f);
    }

    void Update()
    {
        if (this.player == null) return;

        Vector3 playerPos = this.player.transform.position;
        float alt = Mathf.Max(0f, playerPos.y + 2f);

        bool inBossArena = climbManager != null && !climbManager.endlessMode && alt >= climbManager.bossAltitude - 4.5f;

        float targetCamX = inBossArena ? Mathf.Clamp(playerPos.x * 0.42f, -2.6f, 2.6f) : 0f;
        float camX = Mathf.Lerp(transform.position.x, targetCamX, Time.deltaTime * 4.5f);
        Vector3 basePos = new Vector3(camX, playerPos.y, -10f);

        // 進入月球 Boss 戰時自動拉遠鏡頭視野以完整呈現寬廣競技場
        if (this.cam != null)
        {
            float targetSize = inBossArena ? 6.8f : 5.0f;
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetSize, Time.deltaTime * 3.5f);
        }

        // 畫面震動位移
        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.deltaTime;
            Vector2 offset = Random.insideUnitCircle * shakeMagnitude;
            transform.position = basePos + new Vector3(offset.x, offset.y, 0f);
        }
        else
        {
            transform.position = basePos;
        }

        // 依海拔高度由地表晴空逐漸暗化至宇宙深空
        float spaceFactor = Mathf.Clamp01((alt - 14f) / 28f);
        if (this.cam != null)
        {
            if (alt < 22f)
            {
                cam.backgroundColor = Color.Lerp(surfaceColor, twilightColor, alt / 22f);
            }
            else
            {
                cam.backgroundColor = Color.Lerp(twilightColor, spaceColor, Mathf.Clamp01((alt - 22f) / 22f));
            }
        }

        // 更新閃爍星空與高空月球視覺
        if (starRenderers != null)
        {
            for (int i = 0; i < starRenderers.Length; i++)
            {
                if (starRenderers[i] == null) continue;
                float twinkle = 0.55f + 0.45f * Mathf.Sin(Time.time * 2.4f + starPhases[i]);
                Color c = starRenderers[i].color;
                c.a = spaceFactor * twinkle * 0.92f;
                starRenderers[i].color = c;
            }
        }

        if (moonBackdropRenderer != null)
        {
            float bossAlt = climbManager != null ? climbManager.bossAltitude : 65f;
            float moonProgress = Mathf.Clamp01((alt - 12f) / Mathf.Max(20f, bossAlt - 12f));
            float moonScale = Mathf.Lerp(1.8f, 3.6f, moonProgress);
            moonBackdropRenderer.transform.localScale = Vector3.one * moonScale;
            moonBackdropRenderer.color = new Color(0.98f, 0.95f, 0.85f, inBossArena ? 0.18f : moonProgress * 0.65f);
        }

        if (earthGlowRenderer != null)
        {
            float glowAlpha = Mathf.Clamp01((alt - 18f) / 20f) * Mathf.Clamp01(1f - (alt - 50f) / 30f) * 0.35f;
            earthGlowRenderer.color = new Color(0.24f, 0.60f, 0.96f, glowAlpha);
        }
    }
}
