using System.Collections;
using UnityEngine;

/// <summary>
/// 消失雲朵 / 碎裂隕石元件：
/// 玩家踩上後開始抖動並顯示碎裂進度，經過 disappearDelay 後消失並噴出碎屑，隨後於 respawnDelay 後復原。
/// </summary>
public class DisappearingPlatform : MonoBehaviour
{
    public float disappearDelay = 1.8f;
    public float respawnDelay = 3.5f;

    private SpriteRenderer sr;
    private Collider2D col;
    private SpriteRenderer indicatorBar;
    private Vector3 originPos;
    private bool isFading = false;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();
        originPos = transform.position;
        CreateFragileIndicator();
    }

    private void CreateFragileIndicator()
    {
        GameObject bar = new GameObject("FragileBar");
        bar.transform.SetParent(transform, false);
        bar.transform.localPosition = new Vector3(0f, 0.34f, -0.05f);
        bar.transform.localScale = new Vector3(1.45f, 0.08f, 1f);

        indicatorBar = bar.AddComponent<SpriteRenderer>();
        indicatorBar.sprite = ProceduralAudio.GetSoftDotSprite();
        indicatorBar.color = new Color(1f, 0.72f, 0.25f, 0.85f);
        indicatorBar.sortingOrder = 2;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (!isFading && collision.gameObject.name == "cat")
        {
            PlayerController pc = collision.gameObject.GetComponent<PlayerController>();
            if (pc != null) pc.fragileStepped++;
            StartCoroutine(FadeAndRespawn());
        }
    }

    private IEnumerator FadeAndRespawn()
    {
        isFading = true;
        float t = 0f;

        while (t < disappearDelay)
        {
            t += Time.deltaTime;
            float ratio = Mathf.Clamp01(t / disappearDelay);
            transform.position = originPos + new Vector3(Mathf.Sin(t * 48f) * 0.055f, 0f, 0f);
            if (sr != null)
            {
                Color c = sr.color;
                c.a = Mathf.Lerp(1f, 0.22f, ratio);
                sr.color = c;
            }
            if (indicatorBar != null)
            {
                indicatorBar.transform.localScale = new Vector3(Mathf.Lerp(1.45f, 0.05f, ratio), 0.08f, 1f);
                indicatorBar.color = Color.Lerp(new Color(1f, 0.72f, 0.25f, 0.9f), new Color(0.95f, 0.28f, 0.25f, 0.95f), ratio);
            }
            yield return null;
        }

        transform.position = originPos;
        ProceduralAudio.PlayCrumble();
        ProceduralAudio.SpawnBurst(originPos, new Color(0.92f, 0.94f, 0.98f, 0.85f), 8, 2.2f, 0.16f);

        if (sr != null) sr.enabled = false;
        if (indicatorBar != null) indicatorBar.enabled = false;
        if (col != null) col.enabled = false;

        yield return new WaitForSeconds(respawnDelay);

        if (sr != null)
        {
            Color c = sr.color;
            c.a = 1f;
            sr.color = c;
            sr.enabled = true;
        }
        if (indicatorBar != null)
        {
            indicatorBar.transform.localScale = new Vector3(1.45f, 0.08f, 1f);
            indicatorBar.color = new Color(1f, 0.72f, 0.25f, 0.85f);
            indicatorBar.enabled = true;
        }
        if (col != null) col.enabled = true;
        isFading = false;
    }
}
