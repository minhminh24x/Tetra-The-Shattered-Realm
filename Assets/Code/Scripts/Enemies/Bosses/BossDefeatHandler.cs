using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// Xử lý các sự kiện sau khi Boss bị tiêu diệt:
/// 1. Ghi nhận Boss bị hạ + mở khóa màn tiếp theo + Cloud Save (MongoDB)
/// 2. Rớt ngọc (Gem) hoặc tự động trao Gem
/// 3. Mở cổng chặn (nếu có) và chuyển cảnh về Overworld/Hub (nếu bật).
/// </summary>
public class BossDefeatHandler : MonoBehaviour
{
    [Header("Thông tin Boss & Tiến trình")]
    [Tooltip("ID duy nhất của Boss: Rannoch, Scylla, Monstrosity, Sanctyrix, Malakor")]
    public string bossId = "Rannoch";
    [Tooltip("Mức level Overworld sẽ mở khóa sau khi hạ Boss này (0 = không đổi)")]
    public int unlockOverworldLevel = 2;
    public int defeatScoreBonus = 500;

    [Header("Phần thưởng")]
    public GameObject gemPrefab;
    public GemData autoGrantGemData;
    public Transform dropPoint;
    public GameObject arenaExitGateToOpen;

    [Header("Chuyển cảnh")]
    [Tooltip("Tắt đi nếu Boss đang nằm trong VoidKeepBossRushManager")]
    public bool shouldTransitionScene = true;
    public string targetSceneName = "overWorld";
    public string transitionMessage = "BOSS DEFEATED!\nReturning to Overworld...";
    public float delayBeforeTransition = 8f;

    private EnemyHealth _health;
    private bool _hasTriggered = false;

    void Awake()
    {
        _health = GetComponent<EnemyHealth>();
    }

    void OnEnable()
    {
        if (_health != null)
            _health.OnDied += HandleBossDeath;
    }

    void OnDisable()
    {
        if (_health != null)
            _health.OnDied -= HandleBossDeath;
    }

    private void HandleBossDeath()
    {
        if (_hasTriggered) return;
        _hasTriggered = true;

        Debug.Log($"<color=green>[BossDefeat] {bossId} has been defeated!</color>");

        // 1. Ghi nhận tiến trình & Cloud Save
        GameSession.RecordBossDefeat(bossId, defeatScoreBonus, unlockOverworldLevel);

        // 2. Mở cổng thoát (nếu có)
        if (arenaExitGateToOpen != null)
            arenaExitGateToOpen.SetActive(false);

        // 3. Rớt ngọc hoặc tự cấp ngọc nếu chưa thu thập
        SpawnReward();

        // 4. Lưu Cloud Save ngay lập tức
        if (PlayerDataManager.Instance != null)
            PlayerDataManager.Instance.SaveProgress();

        // 5. Chuyển cảnh (nếu bật)
        if (shouldTransitionScene && !string.IsNullOrEmpty(targetSceneName))
            StartCoroutine(TransitionRoutine());
    }

    private void SpawnReward()
    {
        if (gemPrefab != null)
        {
            Vector3 pos = dropPoint != null ? dropPoint.position : transform.position;
            Instantiate(gemPrefab, pos, Quaternion.identity);
            Debug.Log("[BossDefeat] Đã rớt ngọc tại: " + pos);
        }
        else if (autoGrantGemData != null && GemManager.Instance != null)
        {
            GemManager.Instance.CollectGem(autoGrantGemData);
        }
    }

    private IEnumerator TransitionRoutine()
    {
        Debug.Log($"[BossDefeat] Chuẩn bị chuyển cảnh về {targetSceneName} sau {delayBeforeTransition} giây...");
        yield return new WaitForSeconds(delayBeforeTransition);

        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.EnterSceneWithTransition(targetSceneName, transitionMessage);
        }
        else
        {
            SceneManager.LoadScene(targetSceneName);
        }
    }
}
