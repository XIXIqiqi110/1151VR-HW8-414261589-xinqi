using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 程式化音效合成與粒子工具（相容 Unity 6000.2.14f1，無需外部音檔）：
/// - 於執行時合成跳躍、落地、碎裂、受擊、Boss 撞擊、警報、外星光束與過關音效
/// - 提供輕量 2D 爆發粒子與跨平台繁體中文動態字型工具
/// </summary>
public class ProceduralAudio : MonoBehaviour
{
    public static ProceduralAudio Instance { get; private set; }

    private AudioSource sfxSource;
    private AudioClip jumpClip;
    private AudioClip landClip;
    private AudioClip crumbleClip;
    private AudioClip hitClip;
    private AudioClip bossHitClip;
    private AudioClip warningClip;
    private AudioClip alienBeamClip;
    private AudioClip clearClip;

    private static Sprite softDotSprite;
    private static readonly Dictionary<int, Font> cachedFonts = new Dictionary<int, Font>();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        sfxSource = GetComponent<AudioSource>();
        if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;

        jumpClip = CreateSweepClip("SFX_Jump", 0.14f, 320f, 660f, 0.24f, false);
        landClip = CreateSweepClip("SFX_Land", 0.08f, 165f, 75f, 0.16f, false);
        crumbleClip = CreateNoiseClip("SFX_Crumble", 0.18f, 0.18f);
        hitClip = CreateSweepClip("SFX_Hit", 0.22f, 240f, 70f, 0.30f, true);
        bossHitClip = CreateBossHitClip();
        warningClip = CreateWarningClip();
        alienBeamClip = CreateAlienClip();
        clearClip = CreateClearFanfareClip();
    }

    public static void PlayJump() { if (Instance != null) Instance.sfxSource.PlayOneShot(Instance.jumpClip, 0.85f); }
    public static void PlayLand() { if (Instance != null) Instance.sfxSource.PlayOneShot(Instance.landClip, 0.65f); }
    public static void PlayCrumble() { if (Instance != null) Instance.sfxSource.PlayOneShot(Instance.crumbleClip, 0.75f); }
    public static void PlayHit() { if (Instance != null) Instance.sfxSource.PlayOneShot(Instance.hitClip, 0.9f); }
    public static void PlayBossHit() { if (Instance != null) Instance.sfxSource.PlayOneShot(Instance.bossHitClip, 0.95f); }
    public static void PlayWarning() { if (Instance != null) Instance.sfxSource.PlayOneShot(Instance.warningClip, 0.7f); }
    public static void PlayAlienBeam() { if (Instance != null) Instance.sfxSource.PlayOneShot(Instance.alienBeamClip, 0.8f); }
    public static void PlayClear() { if (Instance != null) Instance.sfxSource.PlayOneShot(Instance.clearClip, 0.9f); }

    /// <summary>
    /// 取得支援繁體中文的系統動態字型（Windows 微軟正黑體 / macOS 蘋方體）
    /// </summary>
    public static Font GetChineseFont(int size)
    {
        if (cachedFonts.TryGetValue(size, out Font existing) && existing != null)
        {
            return existing;
        }

        string[] fontCandidates = new[]
        {
            "Microsoft JhengHei",
            "Microsoft JhengHei UI",
            "PingFang TC",
            "Noto Sans TC",
            "Heiti TC",
            "Segoe UI",
            "Arial"
        };

        Font created = null;
        try
        {
            created = Font.CreateDynamicFontFromOSFont(fontCandidates, size);
        }
        catch
        {
            created = null;
        }
        if (created == null)
        {
            created = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        cachedFonts[size] = created;
        return created;
    }

    /// <summary>
    /// 產生簡易 2D 爆發光點特效（跳躍粉塵、冰雹碎冰、Boss 金色火花、雲朵碎屑）
    /// </summary>
    public static void SpawnBurst(Vector3 worldPos, Color color, int count = 8, float speed = 2.6f, float size = 0.16f)
    {
        Sprite dot = GetSoftDotSprite();
        for (int i = 0; i < count; i++)
        {
            GameObject p = new GameObject("VfxDot");
            p.transform.position = worldPos + new Vector3(Random.Range(-0.15f, 0.15f), Random.Range(-0.1f, 0.1f), 0f);
            p.transform.localScale = Vector3.one * Random.Range(size * 0.65f, size * 1.25f);

            SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
            sr.sprite = dot;
            sr.color = color;
            sr.sortingOrder = 8;

            SimpleBurstParticle bp = p.AddComponent<SimpleBurstParticle>();
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float spd = Random.Range(speed * 0.4f, speed);
            bp.velocity = new Vector2(Mathf.Cos(angle) * spd, Mathf.Sin(angle) * spd + 0.8f);
            bp.lifeTime = Random.Range(0.28f, 0.52f);
        }
    }

    public static Sprite GetSoftDotSprite()
    {
        if (softDotSprite != null) return softDotSprite;

        int res = 32;
        Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float center = (res - 1) * 0.5f;
        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / center;
                float a = Mathf.Clamp01(1f - dist * dist);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        softDotSprite = Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f), 32f);
        return softDotSprite;
    }

    private AudioClip CreateSweepClip(string name, float duration, float startFreq, float endFreq, float volume, bool square)
    {
        int sr = 44100;
        int len = Mathf.Max(1, Mathf.FloorToInt(sr * duration));
        float[] data = new float[len];
        float phase = 0f;
        for (int i = 0; i < len; i++)
        {
            float t = (float)i / len;
            float freq = Mathf.Lerp(startFreq, endFreq, t);
            phase += 2f * Mathf.PI * freq / sr;
            float env = (1f - t) * (1f - t);
            float wave = square ? Mathf.Sign(Mathf.Sin(phase)) * 0.6f : Mathf.Sin(phase);
            data[i] = wave * env * volume;
        }
        AudioClip clip = AudioClip.Create(name, len, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip CreateNoiseClip(string name, float duration, float volume)
    {
        int sr = 44100;
        int len = Mathf.Max(1, Mathf.FloorToInt(sr * duration));
        float[] data = new float[len];
        System.Random rng = new System.Random(1337);
        float lp = 0f;
        for (int i = 0; i < len; i++)
        {
            float t = (float)i / len;
            float n = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp = Mathf.Lerp(lp, n, 0.25f);
            data[i] = lp * (1f - t) * volume;
        }
        AudioClip clip = AudioClip.Create(name, len, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip CreateBossHitClip()
    {
        int sr = 44100;
        float duration = 0.26f;
        int len = Mathf.FloorToInt(sr * duration);
        float[] data = new float[len];
        float p1 = 0f, p2 = 0f;
        for (int i = 0; i < len; i++)
        {
            float t = (float)i / len;
            p1 += 2f * Mathf.PI * Mathf.Lerp(190f, 520f, t) / sr;
            p2 += 2f * Mathf.PI * Mathf.Lerp(520f, 880f, t) / sr;
            float env = (1f - t);
            data[i] = (Mathf.Sin(p1) * 0.6f + Mathf.Sin(p2) * 0.4f) * env * 0.28f;
        }
        AudioClip clip = AudioClip.Create("SFX_BossHit", len, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip CreateWarningClip()
    {
        int sr = 44100;
        float duration = 0.22f;
        int len = Mathf.FloorToInt(sr * duration);
        float[] data = new float[len];
        float phase = 0f;
        for (int i = 0; i < len; i++)
        {
            float t = (float)i / len;
            float freq = t < 0.5f ? 780f : 620f;
            phase += 2f * Mathf.PI * freq / sr;
            float env = Mathf.Sin(t * Mathf.PI);
            data[i] = Mathf.Sin(phase) * env * 0.2f;
        }
        AudioClip clip = AudioClip.Create("SFX_Warning", len, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip CreateAlienClip()
    {
        int sr = 44100;
        float duration = 0.55f;
        int len = Mathf.FloorToInt(sr * duration);
        float[] data = new float[len];
        float phase = 0f;
        for (int i = 0; i < len; i++)
        {
            float t = (float)i / len;
            float lfo = Mathf.Sin(t * 24f) * 140f;
            float freq = 520f + lfo - t * 90f;
            phase += 2f * Mathf.PI * freq / sr;
            float env = Mathf.Sin(t * Mathf.PI);
            data[i] = Mathf.Sin(phase) * env * 0.22f;
        }
        AudioClip clip = AudioClip.Create("SFX_AlienBeam", len, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip CreateClearFanfareClip()
    {
        int sr = 44100;
        float[] notes = new[] { 523.25f, 659.25f, 783.99f, 1046.5f };
        float noteDur = 0.13f;
        int totalLen = Mathf.FloorToInt(sr * (notes.Length * noteDur + 0.22f));
        float[] data = new float[totalLen];
        for (int n = 0; n < notes.Length; n++)
        {
            int start = Mathf.FloorToInt(n * noteDur * sr);
            int dur = Mathf.FloorToInt((n == notes.Length - 1 ? 0.34f : noteDur) * sr);
            float phase = 0f;
            for (int i = 0; i < dur && start + i < totalLen; i++)
            {
                float t = (float)i / dur;
                phase += 2f * Mathf.PI * notes[n] / sr;
                float env = Mathf.Sin(Mathf.Min(1f, t * 6f) * Mathf.PI * 0.5f) * (1f - t);
                data[start + i] += Mathf.Sin(phase) * env * 0.24f;
            }
        }
        AudioClip clip = AudioClip.Create("SFX_Clear", totalLen, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }
}

public class SimpleBurstParticle : MonoBehaviour
{
    public Vector2 velocity;
    public float lifeTime = 0.4f;
    private float age = 0f;
    private SpriteRenderer sr;
    private Color baseColor;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr != null) baseColor = sr.color;
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= lifeTime)
        {
            Destroy(gameObject);
            return;
        }

        velocity.y -= 5.5f * Time.deltaTime;
        transform.position += (Vector3)(velocity * Time.deltaTime);
        if (sr != null)
        {
            Color c = baseColor;
            c.a = Mathf.Lerp(baseColor.a, 0f, age / lifeTime);
            sr.color = c;
        }
    }
}
