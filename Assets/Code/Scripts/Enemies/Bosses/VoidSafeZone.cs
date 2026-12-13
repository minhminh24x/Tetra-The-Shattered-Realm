using UnityEngine;

/// <summary>
/// Vùng an toàn xuất hiện trong Phase 3 của Malakor ("The End" — Void Collapse).
/// Player đứng trong vùng này sẽ được bảo vệ khỏi vụ nổ toàn đấu trường.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class VoidSafeZone : MonoBehaviour
{
    public static VoidSafeZone ActiveInstance { get; private set; }

    public bool IsPlayerInside { get; private set; }

    [Header("Visual Pulse")]
    public float pulseSpeed = 4f;
    public float minAlpha = 0.45f;
    public float maxAlpha = 0.9f;

    private SpriteRenderer _sr;

    void Awake()
    {
        ActiveInstance = this;
        _sr = GetComponentInChildren<SpriteRenderer>();
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    void OnDestroy()
    {
        if (ActiveInstance == this)
            ActiveInstance = null;
    }

    void Update()
    {
        if (_sr != null)
        {
            float t = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f;
            Color c = _sr.color;
            c.a = Mathf.Lerp(minAlpha, maxAlpha, t);
            _sr.color = c;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            IsPlayerInside = true;
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            IsPlayerInside = true;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            IsPlayerInside = false;
    }
}
