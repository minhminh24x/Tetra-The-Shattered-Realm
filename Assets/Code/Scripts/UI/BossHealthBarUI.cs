using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Thanh máu HUD dùng chung cho tất cả Boss (Rannoch, Scylla, Monstrosity, Sanctyrix, Malakor).
/// Tự động lắng nghe EnemyHealth.OnHealthChanged và ẩn đi khi Boss bị hạ.
/// </summary>
public class BossHealthBarUI : MonoBehaviour
{
    [Header("UI References")]
    public GameObject panelRoot;
    public Slider healthSlider;
    public TextMeshProUGUI bossNameText;
    public TextMeshProUGUI phaseText;
    public TextMeshProUGUI hpValueText;

    [Header("Optional Auto-Bind on Start")]
    public EnemyHealth initialBoss;
    public string initialBossName = "Guardian";

    private EnemyHealth _boundBoss;

    void Start()
    {
        if (initialBoss != null)
        {
            BindBoss(initialBoss, initialBossName);
        }
        else if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }

    public void BindBoss(EnemyHealth boss, string displayName, int phase = 1)
    {
        Unbind();
        if (boss == null) return;

        _boundBoss = boss;
        _boundBoss.OnHealthChanged += HandleHealthChanged;
        _boundBoss.OnDied += HandleBossDied;

        if (panelRoot != null) panelRoot.SetActive(true);
        if (bossNameText != null) bossNameText.text = displayName;
        SetPhase(phase);

        int maxHp = boss.MaxHP > 0 ? boss.MaxHP : (boss.data != null ? boss.data.maxHP : 100);
        int curHp = boss.CurrentHP > 0 ? boss.CurrentHP : maxHp;
        HandleHealthChanged(curHp, maxHp);
    }

    public void SetPhase(int phase)
    {
        if (phaseText != null)
            phaseText.text = $"PHASE {phase}";
    }

    private void HandleHealthChanged(int current, int max)
    {
        if (healthSlider != null)
        {
            healthSlider.maxValue = Mathf.Max(1, max);
            healthSlider.value = Mathf.Clamp(current, 0, max);
        }

        if (hpValueText != null)
            hpValueText.text = $"{current} / {max}";
    }

    private void HandleBossDied()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);
        Unbind();
    }

    private void Unbind()
    {
        if (_boundBoss == null) return;
        _boundBoss.OnHealthChanged -= HandleHealthChanged;
        _boundBoss.OnDied -= HandleBossDied;
        _boundBoss = null;
    }

    void OnDestroy()
    {
        Unbind();
    }
}
