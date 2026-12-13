using System.Collections;
using UnityEngine;

/// <summary>
/// Cơ chế tự nổ 1 giây sau khi chết của quái Imp (Map 4 — Fire Realm theo GDD).
/// Gắn lên prefab Imp cùng với EnemyHealth.
/// </summary>
[RequireComponent(typeof(EnemyHealth))]
public class ExplodingImpDeath : MonoBehaviour
{
    public float explodeDelay = 1.0f;
    public float explodeRadius = 2.4f;
    public int explodeDamage = 22;
    public GameObject explosionVfxPrefab;

    private EnemyHealth _health;

    void Awake()
    {
        _health = GetComponent<EnemyHealth>();
    }

    void OnEnable()
    {
        if (_health != null)
            _health.OnDied += HandleDied;
    }

    void OnDisable()
    {
        if (_health != null)
            _health.OnDied -= HandleDied;
    }

    private void HandleDied()
    {
        // Chạy Coroutine nổ sau 1s (EnemyHealth hủy object sau 1.5s nên kịp nổ)
        StartCoroutine(ExplodeRoutine());
    }

    private IEnumerator ExplodeRoutine()
    {
        SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
        float elapsed = 0f;
        while (elapsed < explodeDelay)
        {
            if (sr != null)
                sr.color = Mathf.FloorToInt(elapsed * 12f) % 2 == 0 ? Color.red : Color.yellow;
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (explosionVfxPrefab != null)
        {
            GameObject vfx = Instantiate(explosionVfxPrefab, transform.position, Quaternion.identity);
            Destroy(vfx, 1.5f);
        }

        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, explodeRadius);
        foreach (var hit in hits)
        {
            if (!hit.CompareTag("Player")) continue;
            hit.GetComponentInParent<PlayerHealth>()?.TakeDamage(explodeDamage);
            break;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.25f, 0f, 0.45f);
        Gizmos.DrawWireSphere(transform.position, explodeRadius);
    }
}
