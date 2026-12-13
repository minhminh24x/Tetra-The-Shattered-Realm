using System.Collections.Generic;
using UnityEngine;

public class SkillProjectile : MonoBehaviour
{
    public float speed = 10f;
    public float lifeTime = 1.5f;
    public int baseDamage = 25;
    public bool pierceEnemies = false;
    public LayerMask environmentLayer;

    private Vector2 _direction = Vector2.right;
    private int _damage;
    private bool _isCrit;
    private readonly HashSet<int> _hitIds = new HashSet<int>();

    public void Initialize(Vector2 direction, int damage, bool isCrit = false)
    {
        _direction = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
        _damage = damage > 0 ? damage : baseDamage;
        _isCrit = isCrit;

        if (_direction.x < 0f)
        {
            Vector3 s = transform.localScale;
            s.x = -Mathf.Abs(s.x);
            transform.localScale = s;
        }
    }

    void Start()
    {
        if (_damage <= 0) _damage = baseDamage;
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
        if (other == null || other.CompareTag("Player")) return;

        int id = other.gameObject.GetInstanceID();
        if (_hitIds.Contains(id)) return;

        if (other.TryGetComponent(out EnemyHealth enemy))
        {
            _hitIds.Add(id);
            enemy.TakeDamage(_damage, _isCrit);
            if (!pierceEnemies) Destroy(gameObject);
            return;
        }

        if (other.TryGetComponent(out BossHealth boss))
        {
            _hitIds.Add(id);
            boss.TakeDamage(_damage, _isCrit);
            if (!pierceEnemies) Destroy(gameObject);
            return;
        }

        if (environmentLayer.value != 0 && ((1 << other.gameObject.layer) & environmentLayer) != 0)
        {
            Destroy(gameObject);
        }
    }
}
