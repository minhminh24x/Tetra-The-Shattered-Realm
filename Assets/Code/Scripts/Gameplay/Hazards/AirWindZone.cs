using UnityEngine;

/// <summary>
/// Luồng gió đẩy theo hướng cho Map 5 (Air Realm — Floating Islands).
/// Kết hợp được với cả PlayerMovement.SetExternalWind và vật lý Rigidbody2D.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class AirWindZone : MonoBehaviour
{
    [Tooltip("Vector vận tốc gió (vd: (-4, 0) thổi ngược sang trái, (0, 8) luồng khí bốc lên)")]
    public Vector2 windVelocity = new Vector2(-4.5f, 0f);
    public bool pulsingGust = false;
    public float gustFrequency = 1.2f;

    void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        float factor = pulsingGust ? (0.4f + 0.6f * ((Mathf.Sin(Time.time * gustFrequency) + 1f) * 0.5f)) : 1f;
        other.GetComponentInParent<PlayerMovement>()?.SetExternalWind(windVelocity * factor);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        other.GetComponentInParent<PlayerMovement>()?.SetExternalWind(Vector2.zero);
    }
}
