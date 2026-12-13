using UnityEngine;

/// <summary>
/// Lốc xoáy của Boss Sanctyrix (Air Realm) & Malakor Phase 2.
/// Vừa gây sát thương vừa đẩy lùi (knockback) người chơi.
/// </summary>
[DisallowMultipleComponent]
public class TornadoProjectile : MonoBehaviour
{
    public int damage = 16;
    public float speed = 8.5f;
    public float pushForceX = 12f;
    public float pushForceY = 6f;
    public float lifeTime = 4.5f;
    public LayerMask environmentMask;

    private Vector2 _direction = Vector2.left;

    public void Initialize(Vector2 direction, int dmg = 16, float moveSpeed = 8.5f)
    {
        _direction = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.left;
        if (dmg > 0) damage = dmg;
        if (moveSpeed > 0f) speed = moveSpeed;
    }

    void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        transform.Translate(_direction * speed * Time.deltaTime, Space.World);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        HandleHit(other);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        HandleHit(collision.collider);
    }

    private void HandleHit(Collider2D other)
    {
        if (other == null || other.CompareTag("Enemy")) return;

        if (other.CompareTag("Player"))
        {
            PlayerHealth hp = other.GetComponentInParent<PlayerHealth>();
            if (hp != null) hp.TakeDamage(damage);

            Rigidbody2D prb = other.GetComponentInParent<Rigidbody2D>();
            if (prb != null)
            {
                float dirX = _direction.x != 0f ? Mathf.Sign(_direction.x) : 1f;
                prb.linearVelocity = new Vector2(dirX * pushForceX, pushForceY);
            }

            Destroy(gameObject);
            return;
        }

        if (environmentMask.value != 0 && ((1 << other.gameObject.layer) & environmentMask) != 0)
        {
            Destroy(gameObject);
        }
    }
}
