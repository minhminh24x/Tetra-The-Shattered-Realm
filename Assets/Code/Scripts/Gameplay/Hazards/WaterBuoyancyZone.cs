using UnityEngine;

/// <summary>
/// Vùng nước có lực đẩy nổi (Buoyancy) cho Map 3 (Water Realm).
/// Giảm gravityScale khi Player ở trong nước và khôi phục khi rời khỏi nước.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class WaterBuoyancyZone : MonoBehaviour
{
    [Tooltip("GravityScale khi Player ở trong nước (< 1 để nổi chậm theo GDD)")]
    public float waterGravityScale = 0.55f;
    public float waterLinearDamping = 2.5f;
    public float upwardBuoyancyForce = 4.5f;

    private float _savedGravity = 3.5f;
    private float _savedDamping = 0f;
    private bool _hasSaved;

    void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        Rigidbody2D rb = other.GetComponentInParent<Rigidbody2D>();
        if (rb == null) return;

        if (!_hasSaved)
        {
            _savedGravity = rb.gravityScale > 0.1f ? rb.gravityScale : 3.5f;
            _savedDamping = rb.linearDamping;
            _hasSaved = true;
        }

        rb.gravityScale = waterGravityScale;
        rb.linearDamping = waterLinearDamping;
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        Rigidbody2D rb = other.GetComponentInParent<Rigidbody2D>();
        if (rb != null)
        {
            rb.AddForce(Vector2.up * upwardBuoyancyForce, ForceMode2D.Force);
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        Rigidbody2D rb = other.GetComponentInParent<Rigidbody2D>();
        if (rb == null) return;

        rb.gravityScale = _savedGravity;
        rb.linearDamping = _savedDamping;
        _hasSaved = false;
    }
}
