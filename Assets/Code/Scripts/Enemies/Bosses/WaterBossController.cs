using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Boss Scylla (Water Hydra — Map 3 Water Realm).
/// - Phase 1: Bắn đạn nước làm chậm (Waterbolt) + Phun mạch nước ngầm (Geyser) dưới chân Player.
/// - Phase 2 (< 50% HP): Cơ chế Splitting/Summon — triệu hồi quái con nước (tối đa maxMinions) & bắn chùm 3 tia.
/// - Hỗ trợ Void Variant cho Map 6 Boss Rush (70% HP, tốc độ đánh nhanh hơn).
/// </summary>
public class WaterBossController : MonoBehaviour
{
    [Header("Stats & Phase")]
    public float phase2Threshold = 0.5f;
    public bool isVoidVariant = false;

    [Header("Attack Timing")]
    public float attackInterval = 2.8f;
    public Transform firePoint;

    [Header("Skill 1: Waterbolt Volley")]
    public GameObject waterProjectilePrefab;
    public int projectileDamage = 15;
    public float projectileSpeed = 9f;

    [Header("Skill 2: Geyser Eruption")]
    public GameObject geyserWarningPrefab;
    public float geyserTelegraphTime = 1.0f;
    public float geyserRadius = 1.8f;
    public int geyserDamage = 22;

    [Header("Phase 2: Splitting / Minion Summon")]
    public GameObject minionPrefab;
    public int minionsPerSplit = 2;
    public int maxActiveMinions = 4;
    public float summonCooldown = 14f;

    public int CurrentPhase => _isPhase2 ? 2 : 1;

    private bool _isPhase2;
    private bool _isActionInProgress;
    private float _nextActionTime;
    private float _nextSummonTime;
    private readonly List<GameObject> _activeMinions = new List<GameObject>();

    private EnemyController _controller;
    private EnemyHealth _health;
    private Animator _anim;
    private SpriteRenderer _sprite;

    void Awake()
    {
        _controller = GetComponent<EnemyController>();
        _health = GetComponent<EnemyHealth>();
        _anim = GetComponentInChildren<Animator>();
        _sprite = GetComponentInChildren<SpriteRenderer>();
    }

    void Start()
    {
        if (_health != null)
        {
            _health.superArmor = true;
            if (isVoidVariant) ApplyVoidVariantModifiers();
        }
        _nextActionTime = Time.time + 1.5f;
    }

    public void ApplyVoidVariantModifiers()
    {
        isVoidVariant = true;
        if (_health != null)
        {
            int baseMax = _health.data != null ? _health.data.maxHP : 500;
            _health.OverrideMaxHP(Mathf.RoundToInt(baseMax * 0.7f));
        }
        attackInterval *= 0.6f;
        geyserTelegraphTime *= 0.7f;
        if (_sprite != null)
            _sprite.color = new Color(0.55f, 0.3f, 0.95f, 1f);
    }

    void Update()
    {
        if (_health == null || _health.IsDead) return;

        CleanupDeadMinions();
        CheckPhase();

        if (!_isActionInProgress && Time.time >= _nextActionTime)
        {
            ChooseAction();
        }
    }

    private void CleanupDeadMinions()
    {
        for (int i = _activeMinions.Count - 1; i >= 0; i--)
        {
            if (_activeMinions[i] == null)
                _activeMinions.RemoveAt(i);
        }
    }

    private void CheckPhase()
    {
        if (!_isPhase2 && _health.HealthRatio <= phase2Threshold)
        {
            _isPhase2 = true;
            attackInterval *= 0.8f;
            Debug.Log("<color=cyan>[Scylla] Phase 2 — Splitting activated!</color>");
            if (_sprite != null && !isVoidVariant)
                _sprite.color = new Color(0.45f, 0.85f, 1f, 1f);

            // Gọi đợt phân tách ngay khi vào Phase 2
            StartCoroutine(SkillSummonMinions());
        }
    }

    private void ChooseAction()
    {
        Transform target = GetTarget();
        if (target == null) return;

        _controller?.Movement?.FaceDirection(target.position.x - transform.position.x);

        if (_isPhase2 && minionPrefab != null && Time.time >= _nextSummonTime && _activeMinions.Count < maxActiveMinions)
        {
            StartCoroutine(SkillSummonMinions());
            return;
        }

        if (Random.value < 0.55f)
            StartCoroutine(SkillWaterVolley(target));
        else
            StartCoroutine(SkillGeyserEruption(target));
    }

    private Transform GetTarget()
    {
        if (_controller != null && _controller.DetectSensor != null && _controller.DetectSensor.HasTarget)
            return _controller.DetectSensor.Target;

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        return p != null ? p.transform : null;
    }

    private IEnumerator SkillWaterVolley(Transform target)
    {
        _isActionInProgress = true;
        _controller?.SwitchStateToAttack();
        _controller?.Movement?.Stop();

        if (_anim) _anim.SetTrigger("Attack");
        yield return new WaitForSeconds(0.35f);

        if (!_health.IsDead && target != null)
        {
            Vector3 origin = firePoint != null ? firePoint.position : transform.position;
            Vector2 baseDir = ((Vector2)(target.position - origin)).normalized;

            int shots = _isPhase2 ? 3 : 1;
            float spreadAngle = 16f;
            float startAngle = -(shots - 1) * 0.5f * spreadAngle;

            for (int i = 0; i < shots; i++)
            {
                float angle = startAngle + i * spreadAngle;
                Vector2 dir = Quaternion.Euler(0f, 0f, angle) * baseDir;
                SpawnWaterBolt(origin, dir);
            }
        }

        yield return new WaitForSeconds(0.6f);
        FinishAction();
    }

    private void SpawnWaterBolt(Vector3 origin, Vector2 dir)
    {
        if (waterProjectilePrefab == null) return;
        GameObject obj = Instantiate(waterProjectilePrefab, origin, Quaternion.identity);

        if (obj.TryGetComponent(out SlowWaterProjectile slowProj))
        {
            slowProj.Initialize(dir, projectileDamage, projectileSpeed);
        }
        else if (obj.TryGetComponent(out Projectile2D legacyProj))
        {
            legacyProj.Setup(projectileDamage, projectileSpeed, LayerMask.GetMask("Environment", "Ground"));
            legacyProj.Fire(dir);
        }
        else if (obj.TryGetComponent(out Rigidbody2D rb))
        {
            rb.linearVelocity = dir * projectileSpeed;
        }
    }

    private IEnumerator SkillGeyserEruption(Transform target)
    {
        _isActionInProgress = true;
        _controller?.SwitchStateToAttack();
        _controller?.Movement?.Stop();

        Vector3 strikePos = target != null ? target.position : transform.position + Vector3.left * 3f;
        GameObject warning = null;
        if (geyserWarningPrefab != null)
            warning = Instantiate(geyserWarningPrefab, strikePos, Quaternion.identity);

        if (_anim) _anim.SetTrigger("Attack");
        yield return new WaitForSeconds(geyserTelegraphTime);

        if (warning != null) Destroy(warning, 0.5f);
        if (_health.IsDead) yield break;

        Collider2D[] hits = Physics2D.OverlapCircleAll(strikePos, geyserRadius);
        foreach (var hit in hits)
        {
            if (!hit.CompareTag("Player")) continue;
            PlayerHealth ph = hit.GetComponentInParent<PlayerHealth>();
            if (ph != null)
            {
                ph.TakeDamage(geyserDamage);
                Rigidbody2D prb = hit.GetComponentInParent<Rigidbody2D>();
                if (prb != null) prb.linearVelocity = new Vector2(prb.linearVelocity.x, 12f);
                break;
            }
        }

        yield return new WaitForSeconds(0.6f);
        FinishAction();
    }

    private IEnumerator SkillSummonMinions()
    {
        _isActionInProgress = true;
        _nextSummonTime = Time.time + summonCooldown;
        _controller?.SwitchStateToAttack();
        _controller?.Movement?.Stop();

        Debug.Log("<color=cyan>[Scylla] Splitting water minions!</color>");
        yield return new WaitForSeconds(0.5f);

        if (!_health.IsDead && minionPrefab != null)
        {
            for (int i = 0; i < minionsPerSplit && _activeMinions.Count < maxActiveMinions; i++)
            {
                float offsetX = (i % 2 == 0 ? -2.2f : 2.2f) + Random.Range(-0.5f, 0.5f);
                Vector3 spawnPos = transform.position + new Vector3(offsetX, 0.5f, 0f);
                GameObject minion = Instantiate(minionPrefab, spawnPos, Quaternion.identity);
                _activeMinions.Add(minion);
            }
        }

        yield return new WaitForSeconds(0.5f);
        FinishAction();
    }

    private void FinishAction()
    {
        _isActionInProgress = false;
        _nextActionTime = Time.time + attackInterval;
        _controller?.SwitchStateToChase();
    }
}
