using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerHealth : MonoBehaviour
{
    // --- Mở public để các hệ thống Stats/Hotbar/Save đọc ---
    public int currentHP;
    public float currentMP; // Dùng float để MP hồi mượt theo từng khung hình

    [Header("UI Connection")]
    public HealthBarUI healthBar; // Thanh máu
    public HealthBarUI mpBar;     // Thanh Mana
    public HealthBarUI expBar;    // Thanh EXP

    [Header("Combat & Survival (GDD Mechanics)")]
    [Tooltip("Thời gian bất tử sau khi dính đòn (mặc định 1.0s theo GDD)")]
    public float iFrameDuration = 1.0f;
    [Tooltip("Bật tự động hồi sinh (Void Rebirth) tại Checkpoint hoặc Hub khi hết máu")]
    public bool enableVoidRebirth = true;
    public float voidRebirthDelay = 2.0f;
    public string fallbackHubScene = "hubMap";
    [Tooltip("Giảm sát thương cố định (Flat Defense từ trang bị)")]
    public int armorDefense = 0;

    public bool IsDead => isDead;
    public bool IsInvincible => _externalInvincible || _iFrameActive;

    public event Action<int, int> OnHealthChanged;
    public event Action<float, int> OnManaChanged;
    public event Action OnPlayerDied;

    private bool isDead;
    private bool _iFrameActive;
    private bool _externalInvincible;
    private float _defaultGravityScale = 3.5f;
    private RigidbodyConstraints2D _defaultConstraints;

    private Animator anim;
    private Collider2D col;
    private SpriteRenderer spriteRenderer;
    private Rigidbody2D rb;
    private PlayerStats stats;
    private Coroutine _iFrameRoutine;

    void Awake()
    {
        anim = GetComponent<Animator>();
        col = GetComponent<Collider2D>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        stats = GetComponent<PlayerStats>();

        if (rb != null)
        {
            _defaultGravityScale = rb.gravityScale > 0f ? rb.gravityScale : 3.5f;
            _defaultConstraints = rb.constraints;
        }
    }

    void Start()
    {
        if (stats != null)
        {
            stats.Recalculate();

            if (GameSession.IsLoggedIn && !GameSession.IsNewGame)
            {
                currentHP = Mathf.Clamp(GameSession.CurrentHealth, 1, stats.maxHP);
                currentMP = GameSession.CurrentMana > 0
                    ? Mathf.Clamp(GameSession.CurrentMana, 0, stats.maxMP)
                    : stats.maxMP;
            }
            else
            {
                currentHP = stats.maxHP;
                currentMP = stats.maxMP;
            }

            UpdateAllUI();
        }
    }

    void Update()
    {
        if (isDead || stats == null) return;

        // Hồi Mana tự động: 1 MP/s + (INT * 0.2 MP/s)
        if (currentMP < stats.maxMP)
        {
            currentMP = Mathf.Min(stats.maxMP, currentMP + stats.manaRegen * Time.deltaTime);
            if (mpBar != null) mpBar.SetHealth((int)currentMP);
            OnManaChanged?.Invoke(currentMP, stats.maxMP);
        }

        // Cập nhật thanh EXP
        if (expBar != null)
        {
            expBar.SetMaxHealth(stats.GetNextLevelExp());
            expBar.SetHealth(stats.currentExp);
        }
    }

    public void SetInvincible(bool invincible)
    {
        _externalInvincible = invincible;
    }

    public bool UseMana(int amount)
    {
        if (currentMP >= amount)
        {
            currentMP -= amount;
            if (mpBar != null) mpBar.SetHealth((int)currentMP);
            if (stats != null) OnManaChanged?.Invoke(currentMP, stats.maxMP);
            return true;
        }
        Debug.Log("<color=blue>[PlayerHealth] Không đủ Mana!</color>");
        return false;
    }

    public void Heal(int amount)
    {
        if (isDead || amount <= 0) return;
        int maxHp = stats != null ? stats.maxHP : 100;
        currentHP = Mathf.Min(maxHp, currentHP + amount);
        if (healthBar != null) healthBar.SetHealth(currentHP);
        OnHealthChanged?.Invoke(currentHP, maxHp);
    }

    public void RestoreMana(float amount)
    {
        if (isDead || amount <= 0f) return;
        int maxMp = stats != null ? stats.maxMP : 50;
        currentMP = Mathf.Min(maxMp, currentMP + amount);
        if (mpBar != null) mpBar.SetHealth((int)currentMP);
        OnManaChanged?.Invoke(currentMP, maxMp);
    }

    public void LevelUpRestore()
    {
        if (stats == null) return;
        currentHP = stats.maxHP;
        currentMP = stats.maxMP;
        UpdateAllUI();
    }

    public void UpdateAllUI()
    {
        if (stats == null) return;
        if (healthBar != null) { healthBar.SetMaxHealth(stats.maxHP); healthBar.SetHealth(currentHP); }
        if (mpBar != null) { mpBar.SetMaxHealth(stats.maxMP); mpBar.SetHealth((int)currentMP); }
        if (expBar != null) { expBar.SetMaxHealth(stats.GetNextLevelExp()); expBar.SetHealth(stats.currentExp); }

        OnHealthChanged?.Invoke(currentHP, stats.maxHP);
        OnManaChanged?.Invoke(currentMP, stats.maxMP);
    }

    // ==========================================================
    // DAMAGE / I-FRAMES / VOID REBIRTH
    // ==========================================================

    public void TakeDamage(int dmg)
    {
        TakeDamage(dmg, false);
    }

    public void TakeDamage(int dmg, bool ignoreIFrames)
    {
        if (isDead || dmg <= 0) return;
        if (!ignoreIFrames && IsInvincible) return;

        int finalDamage = Mathf.Max(1, dmg - armorDefense);
        currentHP = Mathf.Max(0, currentHP - finalDamage);

        int maxHp = stats != null ? stats.maxHP : 100;
        if (healthBar != null) healthBar.SetHealth(currentHP);
        OnHealthChanged?.Invoke(currentHP, maxHp);

        if (currentHP <= 0)
        {
            Die();
        }
        else
        {
            Hurt();
            if (iFrameDuration > 0f)
            {
                if (_iFrameRoutine != null) StopCoroutine(_iFrameRoutine);
                _iFrameRoutine = StartCoroutine(IFrameCoroutine());
            }
        }
    }

    private IEnumerator IFrameCoroutine()
    {
        _iFrameActive = true;
        float elapsed = 0f;
        bool visible = true;

        while (elapsed < iFrameDuration && !isDead)
        {
            if (spriteRenderer != null)
            {
                visible = !visible;
                Color c = spriteRenderer.color;
                c.a = visible ? 1f : 0.35f;
                spriteRenderer.color = c;
            }
            yield return new WaitForSeconds(0.1f);
            elapsed += 0.1f;
        }

        if (spriteRenderer != null)
        {
            Color c = spriteRenderer.color;
            c.a = 1f;
            spriteRenderer.color = c;
        }
        _iFrameActive = false;
    }

    void Hurt()
    {
        if (anim != null)
            anim.SetTrigger("hurt");
    }

    void Die()
    {
        if (isDead) return;
        isDead = true;
        _iFrameActive = false;

        if (spriteRenderer != null)
        {
            Color c = spriteRenderer.color;
            c.a = 1f;
            spriteRenderer.color = c;
        }

        if (anim != null)
            anim.SetTrigger("death");

        PlayerMovement move = GetComponent<PlayerMovement>();
        if (move != null) move.enabled = false;

        PlayerCombat combat = GetComponent<PlayerCombat>();
        if (combat != null) combat.enabled = false;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeAll;
        }

        OnPlayerDied?.Invoke();

        if (enableVoidRebirth)
            StartCoroutine(VoidRebirthRoutine());
    }

    private IEnumerator VoidRebirthRoutine()
    {
        yield return new WaitForSeconds(voidRebirthDelay);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.RevivePlayerAtCheckpoint();
        }
        else if (!string.IsNullOrEmpty(fallbackHubScene))
        {
            if (SceneTransitionManager.Instance != null)
                SceneTransitionManager.Instance.EnterSceneWithTransition(fallbackHubScene, "VOID REBIRTH\nReturning to Aethelgard...");
            else
                SceneManager.LoadScene(fallbackHubScene);
        }
        else
        {
            Revive();
        }
    }

    public void Revive()
    {
        isDead = false;
        _iFrameActive = false;
        _externalInvincible = false;

        if (stats != null)
        {
            stats.Recalculate();
            currentHP = stats.maxHP;
            currentMP = stats.maxMP;
        }
        else
        {
            currentHP = 100;
            currentMP = 50;
        }

        if (rb != null)
        {
            rb.constraints = _defaultConstraints;
            rb.gravityScale = _defaultGravityScale;
            rb.linearVelocity = Vector2.zero;
        }

        PlayerMovement move = GetComponent<PlayerMovement>();
        if (move != null)
        {
            move.enabled = true;
            move.ResetMovementState();
        }

        PlayerCombat combat = GetComponent<PlayerCombat>();
        if (combat != null) combat.enabled = true;

        if (anim != null)
        {
            anim.Rebind();
            anim.Update(0f);
        }

        UpdateAllUI();
    }
}