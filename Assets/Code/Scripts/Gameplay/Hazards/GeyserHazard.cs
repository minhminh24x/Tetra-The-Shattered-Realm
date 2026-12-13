using System.Collections;
using UnityEngine;

/// <summary>
/// Mạch nước phun định kỳ (Geyser) cho Map 3 (Water Realm).
/// Bật/tắt theo chu kỳ, hất tung và gây sát thương nếu Player chạm phải khi đang phun.
/// </summary>
public class GeyserHazard : MonoBehaviour
{
    public GameObject activeWaterStreamObject;
    public Collider2D damageCollider;
    public float idleDuration = 2.5f;
    public float activeDuration = 1.6f;
    public int damage = 15;
    public float launchForceY = 14f;

    private bool _isActive;

    void Start()
    {
        StartCoroutine(GeyserLoop());
    }

    private IEnumerator GeyserLoop()
    {
        while (true)
        {
            SetActiveState(false);
            yield return new WaitForSeconds(idleDuration);

            SetActiveState(true);
            yield return new WaitForSeconds(activeDuration);
        }
    }

    private void SetActiveState(bool active)
    {
        _isActive = active;
        if (activeWaterStreamObject != null) activeWaterStreamObject.SetActive(active);
        if (damageCollider != null) damageCollider.enabled = active;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!_isActive || !other.CompareTag("Player")) return;
        ApplyGeyserHit(other);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (!_isActive || !other.CompareTag("Player")) return;
        ApplyGeyserHit(other);
    }

    private void ApplyGeyserHit(Collider2D other)
    {
        other.GetComponentInParent<PlayerHealth>()?.TakeDamage(damage);
        Rigidbody2D rb = other.GetComponentInParent<Rigidbody2D>();
        if (rb != null)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, launchForceY);
    }
}
