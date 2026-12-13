using UnityEngine;

/// <summary>
/// Sàn băng/nước trơn trượt cho Map 3 (Water Realm).
/// Gắn lên Trigger phía trên sàn băng để giảm ma sát di chuyển của Player.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class SlipperySurfaceZone : MonoBehaviour
{
    [Range(0.75f, 0.98f)]
    public float slipperiness = 0.93f;

    void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        other.GetComponentInParent<PlayerMovement>()?.SetSlippery(true, slipperiness);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        other.GetComponentInParent<PlayerMovement>()?.SetSlippery(false);
    }
}
