using UnityEngine;

/// <summary>
/// Cột Checkpoint (đặt giữa các Scene hoặc Room trong Boss Rush).
/// Khi Player chạm vào: đặt điểm hồi sinh, hồi máu/mana tùy chọn và tự động Cloud Save.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class CheckpointTrigger : MonoBehaviour
{
    public bool restoreHealthAndMana = true;
    public GameObject activatedVisual;
    public Color activatedTint = new Color(0.25f, 0.9f, 1f, 1f);

    private bool _isActivated;

    void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (_isActivated || !other.CompareTag("Player")) return;
        _isActivated = true;

        if (GameManager.Instance != null)
            GameManager.Instance.SavePlayer(transform.position);
        else if (PlayerDataManager.Instance != null)
            PlayerDataManager.Instance.SaveProgress();

        if (restoreHealthAndMana)
        {
            other.GetComponentInParent<PlayerHealth>()?.LevelUpRestore();
        }

        if (activatedVisual != null)
            activatedVisual.SetActive(true);

        SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
        if (sr != null) sr.color = activatedTint;

        Debug.Log($"<color=cyan>[Checkpoint] Đã lưu điểm hồi sinh tại {transform.position}</color>");
    }
}
