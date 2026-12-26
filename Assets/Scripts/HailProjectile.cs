using UnityEngine;

/// <summary>
/// 冰雹 / 月球 Boss 能量球投射物：
/// 碰撞玩家後造成物理擊退位移與畫面震動。
/// </summary>
public class HailProjectile : MonoBehaviour
{
    public Vector2 velocity = new Vector2(-1.4f, -8.5f);
    public float knockbackForce = 6.5f;
    public float lifeTime = 5.5f;

    private float timer = 0f;

    void Update()
    {
        transform.position += (Vector3)(velocity * Time.deltaTime);
        transform.Rotate(0f, 0f, 180f * Time.deltaTime);

        timer += Time.deltaTime;
        if (timer >= lifeTime)
        {
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.name == "cat")
        {
            PlayerController pc = other.GetComponent<PlayerController>();
            if (pc != null)
            {
                float dir = other.transform.position.x >= transform.position.x ? 1f : -1f;
                pc.ApplyKnockback(new Vector2(dir * knockbackForce, 3.2f));
            }
            Destroy(gameObject);
        }
    }
}
