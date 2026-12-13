using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Điều phối toàn bộ Map 6 (The Void Keep — Boss Rush) theo GDD:
/// - Wave 1 (Room 2): Void Rannoch & Void Scylla (70% HP, tốc độ đánh nhanh hơn)
/// - Intermission (Room 3): Checkpoint hồi phục HP/MP & Cloud Save
/// - Wave 2 (Room 4): Void Monstrosity & Void Sanctyrix
/// - Intermission: Hồi phục trước trận cuối
/// - Wave 3 (Room 5): Final Showdown — Malakor (3 Phase)
/// - Victory: Khôi phục Tetra Core, lưu Cloud Save và chuyển cảnh Victory/Credits.
/// </summary>
public class VoidKeepBossRushManager : MonoBehaviour
{
    [Header("Wave 1 — Void Rannoch & Void Scylla")]
    public GameObject voidRannochPrefab;
    public GameObject voidScyllaPrefab;
    public Transform wave1SpawnLeft;
    public Transform wave1SpawnRight;

    [Header("Wave 2 — Void Monstrosity & Void Sanctyrix")]
    public GameObject voidMonstrosityPrefab;
    public GameObject voidSanctyrixPrefab;
    public Transform wave2SpawnLeft;
    public Transform wave2SpawnRight;

    [Header("Wave 3 — Final Boss Malakor")]
    public GameObject malakorPrefab;
    public Transform malakorSpawnPoint;

    [Header("UI & Transitions")]
    public BossHealthBarUI bossHud;
    public TextMeshProUGUI announcementText;
    public float intermissionSeconds = 5f;
    public string victorySceneName = "hubMap";
    public string victoryMessage = "TETRA CORE RESTORED!\nAethelgard is saved!";

    private int _aliveInCurrentWave;
    private bool _rushStarted;

    public void StartBossRush()
    {
        if (_rushStarted) return;
        _rushStarted = true;
        StartCoroutine(BossRushSequence());
    }

    void Start()
    {
        // Tự động bắt đầu sau 1.5s khi vào arena nếu không gọi thủ công từ trigger
        StartCoroutine(AutoStartDelay());
    }

    private IEnumerator AutoStartDelay()
    {
        yield return new WaitForSeconds(1.5f);
        StartBossRush();
    }

    private IEnumerator BossRushSequence()
    {
        // --- WAVE 1 ---
        ShowAnnouncement("THE VOID KEEP — WAVE I\nVOID RANNOCH & VOID SCYLLA");
        yield return new WaitForSeconds(2.2f);
        ClearAnnouncement();

        _aliveInCurrentWave = 0;
        SpawnBoss(voidRannochPrefab, wave1SpawnLeft, asVoidVariant: true, bindHud: true, hudName: "Void Rannoch");
        SpawnBoss(voidScyllaPrefab, wave1SpawnRight, asVoidVariant: true, bindHud: false, hudName: "Void Scylla");
        yield return new WaitUntil(() => _aliveInCurrentWave <= 0);

        GameSession.RecordBossDefeat("Void_Rannoch", 300);
        GameSession.RecordBossDefeat("Void_Scylla", 300);
        yield return StartCoroutine(IntermissionHeal("WAVE I CLEARED — VOID CHECKPOINT"));

        // --- WAVE 2 ---
        ShowAnnouncement("THE VOID KEEP — WAVE II\nVOID MONSTROSITY & VOID SANCTYRIX");
        yield return new WaitForSeconds(2.2f);
        ClearAnnouncement();

        _aliveInCurrentWave = 0;
        SpawnBoss(voidMonstrosityPrefab, wave2SpawnLeft, asVoidVariant: true, bindHud: true, hudName: "Void Monstrosity");
        SpawnBoss(voidSanctyrixPrefab, wave2SpawnRight, asVoidVariant: true, bindHud: false, hudName: "Void Sanctyrix");
        yield return new WaitUntil(() => _aliveInCurrentWave <= 0);

        GameSession.RecordBossDefeat("Void_Monstrosity", 400);
        GameSession.RecordBossDefeat("Void_Sanctyrix", 400);
        yield return StartCoroutine(IntermissionHeal("WAVE II CLEARED — PREPARE FOR THE EMPEROR"));

        // --- WAVE 3: MALAKOR ---
        ShowAnnouncement("FINAL SHOWDOWN\nMALAKOR, THE VOID EMPEROR");
        yield return new WaitForSeconds(2.5f);
        ClearAnnouncement();

        _aliveInCurrentWave = 0;
        GameObject malakorObj = SpawnBoss(malakorPrefab, malakorSpawnPoint, asVoidVariant: false, bindHud: true, hudName: "Malakor, The Void Emperor");
        if (malakorObj != null && malakorObj.TryGetComponent(out MalakorBossController malakor))
        {
            malakor.OnBossAnnouncement += msg => StartCoroutine(FlashAnnouncement(msg, 2.5f));
            malakor.OnPhaseChanged += phase =>
            {
                if (bossHud != null) bossHud.SetPhase(phase);
            };
        }
        yield return new WaitUntil(() => _aliveInCurrentWave <= 0);

        // --- VICTORY ---
        GameSession.RecordBossDefeat("Malakor", 2000, unlockMapLevel: 6);
        if (PlayerDataManager.Instance != null)
            PlayerDataManager.Instance.SaveProgress();

        ShowAnnouncement(victoryMessage);
        yield return new WaitForSeconds(4.5f);

        if (SceneTransitionManager.Instance != null)
            SceneTransitionManager.Instance.EnterSceneWithTransition(victorySceneName, victoryMessage);
        else if (!string.IsNullOrEmpty(victorySceneName))
            SceneManager.LoadScene(victorySceneName);
    }

    private GameObject SpawnBoss(GameObject prefab, Transform spawnPoint, bool asVoidVariant, bool bindHud, string hudName)
    {
        if (prefab == null) return null;

        Vector3 pos = spawnPoint != null ? spawnPoint.position : transform.position;
        GameObject obj = Instantiate(prefab, pos, Quaternion.identity);

        // Tắt chuyển cảnh riêng lẻ của BossDefeatHandler khi đang ở Boss Rush
        if (obj.TryGetComponent(out BossDefeatHandler handler))
            handler.shouldTransitionScene = false;

        if (asVoidVariant)
        {
            if (obj.TryGetComponent(out EarthBossController eb)) eb.isVoidVariant = true;
            if (obj.TryGetComponent(out WaterBossController wb)) wb.isVoidVariant = true;
            if (obj.TryGetComponent(out FireBossController fb)) fb.isVoidVariant = true;
            if (obj.TryGetComponent(out AirBossController ab)) ab.isVoidVariant = true;
        }

        if (obj.TryGetComponent(out EnemyHealth eh))
        {
            _aliveInCurrentWave++;
            eh.OnDied += () => _aliveInCurrentWave--;
            if (bindHud && bossHud != null)
                bossHud.BindBoss(eh, hudName);
        }

        return obj;
    }

    private IEnumerator IntermissionHeal(string message)
    {
        ShowAnnouncement(message);

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            PlayerHealth ph = player.GetComponent<PlayerHealth>();
            if (ph != null) ph.LevelUpRestore();

            if (GameManager.Instance != null)
                GameManager.Instance.SavePlayer(player.transform.position);
        }

        yield return new WaitForSeconds(intermissionSeconds);
        ClearAnnouncement();
    }

    private IEnumerator FlashAnnouncement(string msg, float duration)
    {
        ShowAnnouncement(msg);
        yield return new WaitForSeconds(duration);
        ClearAnnouncement();
    }

    private void ShowAnnouncement(string msg)
    {
        if (announcementText != null)
        {
            announcementText.gameObject.SetActive(true);
            announcementText.text = msg;
        }
        Debug.Log($"<color=yellow>[VoidKeep] {msg}</color>");
    }

    private void ClearAnnouncement()
    {
        if (announcementText != null)
            announcementText.gameObject.SetActive(false);
    }
}
