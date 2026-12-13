using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Quản lý 4 kỹ năng nguyên tố của The Knight theo GDD:
/// 1. Wind Dash (10 MP, I-Frame)              — Phím LeftCtrl / K (xử lý qua PlayerMovement)
/// 2. Earth Heavy Strike / Spikes (20 MP)     — Phím Z / U
/// 3. Water Aqua Heal (40 MP, 1.0s cast)      — Phím X / I
/// 4. Fire Flame Burst (30 MP, 100% Magic)    — Phím C / O
/// </summary>
public class PlayerElementalSkills : MonoBehaviour
{
    [Header("Unlock Policy")]
    [Tooltip("Nếu bật, người chơi cần thu thập Elemental Gem tương ứng mới dùng được skill đó")]
    public bool requireGemUnlock = false;

    [Header("References")]
    public Transform castPoint;
    public LayerMask enemyLayer;

    [Header("Earth — Heavy Strike / Spikes")]
    public int earthManaCost = 20;
    public float earthCooldown = 4.0f;
    public float earthRadius = 2.8f;
    public float earthForwardOffset = 1.6f;
    public GameObject earthSpikesVfxPrefab;

    [Header("Water — Aqua Heal")]
    public int waterManaCost = 40;
    public float waterCooldown = 8.0f;
    public float waterCastTime = 1.0f;
    public int waterBaseHeal = 30;
    public GameObject aquaHealVfxPrefab;

    [Header("Fire — Flame Burst")]
    public int fireManaCost = 30;
    public float fireCooldown = 3.0f;
    public GameObject flameBurstPrefab;

    public event Action<string, float> OnSkillUsed; // (skillName, cooldownDuration)

    private PlayerHealth _health;
    private PlayerStats _stats;
    private PlayerMovement _movement;
    private Animator _anim;

    private float _nextEarthTime;
    private float _nextWaterTime;
    private float _nextFireTime;
    private bool _isCasting;

    void Awake()
    {
        _health = GetComponent<PlayerHealth>();
        _stats = GetComponent<PlayerStats>();
        _movement = GetComponent<PlayerMovement>();
        _anim = GetComponent<Animator>();
    }

    void Update()
    {
        if (_health != null && _health.IsDead) return;
        if (_isCasting || Keyboard.current == null) return;

        // Earth Spikes (Z hoặc U)
        if (Keyboard.current.zKey.wasPressedThisFrame || Keyboard.current.uKey.wasPressedThisFrame)
            TryCastEarthSpikes();

        // Water Aqua Heal (X hoặc I)
        if (Keyboard.current.xKey.wasPressedThisFrame || Keyboard.current.iKey.wasPressedThisFrame)
            TryCastAquaHeal();

        // Fire Flame Burst (C hoặc O)
        if (Keyboard.current.cKey.wasPressedThisFrame || Keyboard.current.oKey.wasPressedThisFrame)
            TryCastFlameBurst();
    }

    public bool IsSkillUnlocked(GemType gem)
    {
        if (!requireGemUnlock) return true;
        if (GemManager.Instance != null) return GemManager.Instance.IsCollected(gem);
        return GameSession.HasGem(gem);
    }

    public bool TryCastEarthSpikes()
    {
        if (_isCasting || Time.time < _nextEarthTime || !IsSkillUnlocked(GemType.Earth)) return false;
        if (_health != null && !_health.UseMana(earthManaCost)) return false;

        _nextEarthTime = Time.time + earthCooldown;
        OnSkillUsed?.Invoke("EarthSpikes", earthCooldown);

        float facing = _movement != null ? _movement.FacingDirection : Mathf.Sign(transform.localScale.x);
        Vector3 origin = (castPoint != null ? castPoint.position : transform.position) + new Vector3(facing * earthForwardOffset, 0f, 0f);

        if (earthSpikesVfxPrefab != null)
        {
            GameObject vfx = Instantiate(earthSpikesVfxPrefab, origin, Quaternion.identity);
            Destroy(vfx, 1.5f);
        }

        int damage = CalculateMagicDamage(1.1f) + (_stats != null ? _stats.bonusDamage / 2 : 10);
        bool isCrit = _stats != null && UnityEngine.Random.value < _stats.critRate;
        if (isCrit) damage = Mathf.RoundToInt(damage * 1.5f);

        LayerMask mask = enemyLayer.value != 0 ? enemyLayer : ~0;
        Collider2D[] hits = Physics2D.OverlapCircleAll(origin, earthRadius, mask);
        foreach (var hit in hits)
        {
            if (hit.CompareTag("Player")) continue;
            if (hit.TryGetComponent(out EnemyHealth eh)) eh.TakeDamage(damage, isCrit);
            if (hit.TryGetComponent(out BossHealth bh)) bh.TakeDamage(damage, isCrit);
        }

        if (_anim != null) _anim.SetTrigger("attack");
        Debug.Log($"<color=#b45309>[ElementalSkill] Earth Heavy Strike! ({damage} dmg)</color>");
        return true;
    }

    public bool TryCastAquaHeal()
    {
        if (_isCasting || Time.time < _nextWaterTime || !IsSkillUnlocked(GemType.Water)) return false;
        if (_health != null && !_health.UseMana(waterManaCost)) return false;

        _nextWaterTime = Time.time + waterCooldown;
        OnSkillUsed?.Invoke("AquaHeal", waterCooldown);
        StartCoroutine(AquaHealRoutine());
        return true;
    }

    private IEnumerator AquaHealRoutine()
    {
        _isCasting = true;
        if (aquaHealVfxPrefab != null)
        {
            GameObject vfx = Instantiate(aquaHealVfxPrefab, transform.position, Quaternion.identity, transform);
            Destroy(vfx, waterCastTime + 0.5f);
        }

        Debug.Log("<color=cyan>[ElementalSkill] Casting Aqua Heal (1.0s)...</color>");
        yield return new WaitForSeconds(waterCastTime);

        if (_health != null && !_health.IsDead)
        {
            int extraInt = _stats != null ? _stats.extraINT : 0;
            int healAmount = waterBaseHeal + Mathf.RoundToInt(extraInt * 1.5f);
            _health.Heal(healAmount);
            Debug.Log($"<color=cyan>[ElementalSkill] Aqua Heal +{healAmount} HP!</color>");
        }

        _isCasting = false;
    }

    public bool TryCastFlameBurst()
    {
        if (_isCasting || Time.time < _nextFireTime || !IsSkillUnlocked(GemType.Fire)) return false;
        if (_health != null && !_health.UseMana(fireManaCost)) return false;

        _nextFireTime = Time.time + fireCooldown;
        OnSkillUsed?.Invoke("FlameBurst", fireCooldown);

        float facing = _movement != null ? _movement.FacingDirection : Mathf.Sign(transform.localScale.x);
        Vector3 spawnPos = castPoint != null ? castPoint.position : transform.position + Vector3.right * facing;

        int damage = CalculateMagicDamage(1.0f);
        bool isCrit = _stats != null && UnityEngine.Random.value < _stats.critRate;
        if (isCrit) damage = Mathf.RoundToInt(damage * 1.5f);

        if (flameBurstPrefab != null)
        {
            GameObject obj = Instantiate(flameBurstPrefab, spawnPos, Quaternion.identity);
            if (obj.TryGetComponent(out SkillProjectile proj))
                proj.Initialize(new Vector2(facing, 0f), damage, isCrit);
        }
        else
        {
            // Fallback cone burst nếu chưa gán prefab đạn lửa trong Inspector
            Vector3 burstPos = spawnPos + Vector3.right * facing * 1.5f;
            LayerMask mask = enemyLayer.value != 0 ? enemyLayer : ~0;
            Collider2D[] hits = Physics2D.OverlapCircleAll(burstPos, 2.2f, mask);
            foreach (var hit in hits)
            {
                if (hit.CompareTag("Player")) continue;
                if (hit.TryGetComponent(out EnemyHealth eh)) eh.TakeDamage(damage, isCrit);
                if (hit.TryGetComponent(out BossHealth bh)) bh.TakeDamage(damage, isCrit);
            }
        }

        if (_anim != null) _anim.SetTrigger("attack");
        Debug.Log($"<color=orange>[ElementalSkill] Flame Burst! ({damage} magic dmg)</color>");
        return true;
    }

    private int CalculateMagicDamage(float multiplier)
    {
        int totalInt = _stats != null ? (_stats.baseINT + _stats.extraINT) : 50;
        return Mathf.Max(15, Mathf.RoundToInt(totalInt * multiplier));
    }

    public float GetEarthCooldownRemaining() => Mathf.Max(0f, _nextEarthTime - Time.time);
    public float GetWaterCooldownRemaining() => Mathf.Max(0f, _nextWaterTime - Time.time);
    public float GetFireCooldownRemaining() => Mathf.Max(0f, _nextFireTime - Time.time);
}
