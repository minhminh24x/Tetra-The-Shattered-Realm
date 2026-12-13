using UnityEngine;

/// <summary>
/// Vực thẳm vô đáy (Bottomless Abyss) cho Map 5 (Air Realm).
/// Player rơi xuống sẽ lập tức dính Void Rebirth hoặc bị trừ máu & đưa về checkpoint gần nhất.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class AbyssHazardZone : MonoBehaviour
{
    public bool instantVoidRebirth = true;
    public int fallDamage = 35;

    void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        PlayerHealth hp = other.GetComponentInParent<PlayerHealth>();
        if (hp == null) return;

        if (instantVoidRebirth)
        {
            hp.TakeDamage(99999, ignoreIFrames: true);
        }
        else
        {
            hp.TakeDamage(fallDamage, ignoreIFrames: true);
            if (!hp.IsDead && GameManager.Instance != null)
                GameManager.Instance.RespawnPlayer();
        }
    }
}
