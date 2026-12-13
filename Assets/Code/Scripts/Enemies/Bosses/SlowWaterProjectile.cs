using UnityEngine;

/// <summary>
/// Đạn nước (dùng cho Water Spitter & Boss Scylla):
/// Gây sát thương và làm chậm (Slow) tốc độ di chuyển của Player theo GDD.
/// </summary>
[DisallowMultipleComponent]
public class SlowWaterProjectile : MonoBehaviour
{
    public int damage = 12;
    public float speed = 9f;
    public float lifeTime = 4.5f;
    [Range(0.25f, 0.9f)] public float slowMultiplier = 0.55f;
    public float slowDuration = 2.5f;
    public LayerMask environmentMask;

    private Vector2 _direction = Vector2.left;
    private bool _hasHit;

    public void Initialize(Vector2 direction, int dmg, float moveSpeed = 9f)
    {
        _direction = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.left;
        if (dmg > 0) damage = dmg;
        if (moveSpeed > 0f) speed = moveSpeed;

        float angle = Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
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
        if (_hasHit || other == null || other.CompareTag("Enemy")) return;

        if (other.CompareTag("Player"))
        {
            _hasHit = true;
            PlayerHealth hp = other.GetComponentInParent<PlayerHealth>();
            if (hp != null) hp.TakeDamage(damage);

            PlayerMovement move = other.GetComponentInParent<PlayerMovement>();
            if (move != null) move.ApplySlow(slowMultiplier, slowDuration);

            Destroy(gameObject);
            return;
        }

        if (environmentMask.value != 0 && ((1 << other.gameObject.layer) & environmentMask) != 0)
        {
            _hasHit = true;
            Destroy(gameObject);
        }
    }
}
