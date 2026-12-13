using System.Collections.Generic;
using UnityEngine;

public class SkillSlash : MonoBehaviour
{
    public float lifeTime = 0.4f;
    public int baseDamage = 30;

    private int _damage;
    private bool _isCrit;
    private readonly HashSet<int> _hitIds = new HashSet<int>();

    public void Initialize(int damage, bool isCrit = false)
    {
        _damage = damage > 0 ? damage : baseDamage;
        _isCrit = isCrit;
    }

    void Start()
    {
        if (_damage <= 0) _damage = baseDamage;
        Destroy(gameObject, lifeTime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null || other.CompareTag("Player")) return;

        int id = other.gameObject.GetInstanceID();
        if (_hitIds.Contains(id)) return;

        if (other.TryGetComponent(out EnemyHealth enemy))
        {
            _hitIds.Add(id);
            enemy.TakeDamage(_damage, _isCrit);
        }
        else if (other.TryGetComponent(out BossHealth boss))
        {
            _hitIds.Add(id);
            boss.TakeDamage(_damage, _isCrit);
        }
    }
}
