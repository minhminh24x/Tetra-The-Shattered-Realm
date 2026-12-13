using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Final Boss — Malakor (The Void Emperor — Map 6 The Void Keep).
/// Default 2500 HP theo GDD với 3 Phase rõ rệt:
/// - Phase 1 (100% - 70%): Teleporting Melee Duelist (dịch chuyển sau lưng Player và chém combo).
/// - Phase 2 (70% - 30%):  Elemental Master (luân phiên chiêu Đất / Nước / Lửa / Khí từ 4 Guardian).
/// - Phase 3 (30% - 0%):   The Void Collapse (triệu hồi VoidSafeZone + đếm ngược "The End" nổ toàn đấu trường).
/// </summary>
public class MalakorBossController : MonoBehaviour
{
    [Header("Stats & Phase Thresholds")]
    public int defaultMaxHP = 2500;
    public float phase2Threshold = 0.70f;
    public float phase3Threshold = 0.30f;

    [Header("Attack Cadence")]
    public float attackInterval = 2.2f;
    public Transform firePoint;

    [Header("Phase 1: Teleporting Duelist")]
    public float teleportBehindOffset = 2.0f;
    public float teleportDelay = 0.45f;
    public float slashRadius = 2.4f;
    public int slashDamage = 28;

    [Header("Phase 2: Elemental Master Prefabs")]
    public GameObject earthBoulderPrefab;
    public GameObject waterBoltPrefab;
    public GameObject fireExplosionVfxPrefab;
    public GameObject airTornadoPrefab;
    public int elementalDamage = 24;

    [Header("Phase 3: The Void Collapse ('The End')")]
    public GameObject voidSafeZonePrefab;
    public Transform[] safeZoneAnchors;
    public float collapseWarningDuration = 3.5f;
    public float collapseCooldown = 12f;
    public int collapseDamage = 65;

    public int CurrentPhase { get; private set; } = 1;
    public event Action<int> OnPhaseChanged;
    public event Action<string> OnBossAnnouncement;

    private bool _isActionInProgress;
    private float _nextActionTime;
    private float _nextCollapseTime;
    private int _elementalCycleIndex;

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
            _health.immuneToKnockback = true;
            if (_health.data == null)
                _health.OverrideMaxHP(defaultMaxHP);
        }

        _nextActionTime = Time.time + 1.5f;
        OnBossAnnouncement?.Invoke("MALAKOR, THE VOID EMPEROR");
    }

    void Update()
    {
        if (_health == null || _health.IsDead) return;

        UpdatePhaseState();

        if (!_isActionInProgress && Time.time >= _nextActionTime)
        {
            ChooseAction();
        }
    }

    private void UpdatePhaseState()
    {
        float ratio = _health.HealthRatio;

        if (CurrentPhase == 1 && ratio <= phase2Threshold)
        {
            CurrentPhase = 2;
            attackInterval *= 0.85f;
            if (_sprite != null) _sprite.color = new Color(0.8f, 0.55f, 1f, 1f);
            OnPhaseChanged?.Invoke(2);
            OnBossAnnouncement?.Invoke("PHASE II — ELEMENTAL MASTER");
            Debug.Log("<color=magenta>[Malakor] Entering Phase 2: Elemental Master!</color>");
        }
        else if (CurrentPhase < 3 && ratio <= phase3Threshold)
        {
            CurrentPhase = 3;
            attackInterval *= 0.8f;
            _nextCollapseTime = Time.time + 1.0f;
            if (_sprite != null) _sprite.color = new Color(0.55f, 0.15f, 0.95f, 1f);
            OnPhaseChanged?.Invoke(3);
            OnBossAnnouncement?.Invoke("PHASE III — THE VOID COLLAPSE");
            Debug.Log("<color=red>[Malakor] Entering Phase 3: The Void Collapse!</color>");
        }
    }

    private void ChooseAction()
    {
        Transform target = GetTarget();
        if (target == null) return;

        _controller?.Movement?.FaceDirection(target.position.x - transform.position.x);

        if (CurrentPhase == 3 && Time.time >= _nextCollapseTime)
        {
            StartCoroutine(SkillVoidCollapse(target));
            return;
        }

        if (CurrentPhase == 1)
        {
            StartCoroutine(SkillTeleportSlash(target, 2));
        }
        else if (CurrentPhase == 2)
        {
            if (UnityEngine.Random.value < 0.35f)
                StartCoroutine(SkillTeleportSlash(target, 2));
            else
                StartCoroutine(SkillElementalCycle(target));
        }
        else
        {
            // Phase 3: áp lực cao — đan xen Teleport 3 nhát và Elemental
            if (UnityEngine.Random.value < 0.55f)
                StartCoroutine(SkillTeleportSlash(target, 3));
            else
                StartCoroutine(SkillElementalCycle(target));
        }
    }

    private Transform GetTarget()
    {
        if (_controller != null && _controller.DetectSensor != null && _controller.DetectSensor.HasTarget)
            return _controller.DetectSensor.Target;

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        return p != null ? p.transform : null;
    }

    // ==================== PHASE 1 & 3: TELEPORT DUELIST ====================
    private IEnumerator SkillTeleportSlash(Transform target, int comboHits)
    {
        _isActionInProgress = true;
        _controller?.SwitchStateToAttack();
        _controller?.Movement?.Stop();

        for (int i = 0; i < comboHits; i++)
        {
            if (_health.IsDead || target == null) yield break;

            // Fade out
            SetAlpha(0.2f);
            yield return new WaitForSeconds(teleportDelay);

            if (_health.IsDead || target == null) yield break;

            // Dịch chuyển ra phía sau Player
            float playerFacing = target.localScale.x >= 0f ? 1f : -1f;
            Vector3 behindPos = new Vector3(
                target.position.x - playerFacing * teleportBehindOffset,
                transform.position.y,
                transform.position.z
            );
            transform.position = behindPos;
            _controller?.Movement?.FaceDirection(target.position.x - transform.position.x);
            SetAlpha(1f);

            if (_anim) _anim.SetTrigger("Attack");
            yield return new WaitForSeconds(0.22f);

            // Chém gây sát thương
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, slashRadius);
            foreach (var hit in hits)
            {
                if (!hit.CompareTag("Player")) continue;
                PlayerHealth ph = hit.GetComponentInParent<PlayerHealth>();
                if (ph != null)
                {
                    ph.TakeDamage(slashDamage);
                    break;
                }
            }

            yield return new WaitForSeconds(0.35f);
        }

        FinishAction();
    }

    // ==================== PHASE 2: ELEMENTAL MASTER ====================
    private IEnumerator SkillElementalCycle(Transform target)
    {
        _isActionInProgress = true;
        _controller?.SwitchStateToAttack();
        _controller?.Movement?.Stop();

        int element = _elementalCycleIndex % 4;
        _elementalCycleIndex++;

        if (_anim) _anim.SetTrigger("Attack");
        yield return new WaitForSeconds(0.45f);

        if (_health.IsDead || target == null) yield break;

        Vector3 origin = firePoint != null ? firePoint.position : transform.position;
        Vector2 dirToPlayer = ((Vector2)(target.position - origin)).normalized;

        switch (element)
        {
            case 0: // EARTH — Boulders left & right
                SpawnElementProjectile(earthBoulderPrefab, origin, new Vector2(Mathf.Sign(dirToPlayer.x), 0f), 11f);
                SpawnElementProjectile(earthBoulderPrefab, origin, new Vector2(-Mathf.Sign(dirToPlayer.x), 0f), 11f);
                break;

            case 1: // WATER — 3-way slowing fan
                for (int i = -1; i <= 1; i++)
                {
                    Vector2 d = Quaternion.Euler(0f, 0f, i * 18f) * dirToPlayer;
                    SpawnElementProjectile(waterBoltPrefab, origin, d, 9.5f);
                }
                break;

            case 2: // FIRE — Magma AoE Burst around Malakor
                if (fireExplosionVfxPrefab != null)
                {
                    GameObject vfx = Instantiate(fireExplosionVfxPrefab, transform.position, Quaternion.identity);
                    Destroy(vfx, 1.5f);
                }
                Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, 4.5f);
                foreach (var hit in hits)
                {
                    if (!hit.CompareTag("Player")) continue;
                    hit.GetComponentInParent<PlayerHealth>()?.TakeDamage(elementalDamage + 8);
                    break;
                }
                break;

            case 3: // AIR — Twin Tornadoes
                SpawnElementProjectile(airTornadoPrefab, origin, Quaternion.Euler(0f, 0f, -12f) * dirToPlayer, 9f);
                SpawnElementProjectile(airTornadoPrefab, origin, Quaternion.Euler(0f, 0f, 12f) * dirToPlayer, 9f);
                break;
        }

        yield return new WaitForSeconds(0.65f);
        FinishAction();
    }

    private void SpawnElementProjectile(GameObject prefab, Vector3 origin, Vector2 dir, float speed)
    {
        if (prefab == null) return;
        GameObject obj = Instantiate(prefab, origin, Quaternion.identity);

        if (obj.TryGetComponent(out TornadoProjectile tp))
            tp.Initialize(dir, elementalDamage, speed);
        else if (obj.TryGetComponent(out SlowWaterProjectile sp))
            sp.Initialize(dir, elementalDamage, speed);
        else if (obj.TryGetComponent(out Projectile2D p2d))
        {
            p2d.Setup(elementalDamage, speed, LayerMask.GetMask("Environment", "Ground"));
            p2d.Fire(dir);
        }
        else if (obj.TryGetComponent(out Rigidbody2D rb))
        {
            rb.linearVelocity = dir * speed;
            Destroy(obj, 4.5f);
        }
    }

    // ==================== PHASE 3: "THE END" — VOID COLLAPSE ====================
    private IEnumerator SkillVoidCollapse(Transform target)
    {
        _isActionInProgress = true;
        _nextCollapseTime = Time.time + collapseCooldown;
        _controller?.SwitchStateToAttack();
        _controller?.Movement?.Stop();

        OnBossAnnouncement?.Invoke("THE END — ENTER THE SAFE ZONE!");
        Debug.Log("<color=red>[Malakor] Casting THE END (Void Collapse)! Reach the Safe Zone!</color>");

        // Chọn vị trí Safe Zone
        Vector3 safePos;
        if (safeZoneAnchors != null && safeZoneAnchors.Length > 0)
        {
            Transform anchor = safeZoneAnchors[UnityEngine.Random.Range(0, safeZoneAnchors.Length)];
            safePos = anchor.position;
        }
        else
        {
            float offset = UnityEngine.Random.value < 0.5f ? -5f : 5f;
            safePos = new Vector3(transform.position.x + offset, target != null ? target.position.y : transform.position.y, 0f);
        }

        GameObject safeZoneObj = null;
        if (voidSafeZonePrefab != null)
        {
            safeZoneObj = Instantiate(voidSafeZonePrefab, safePos, Quaternion.identity);
        }
        else
        {
            // Tạo SafeZone runtime tối thiểu để mechanic luôn hoạt động kể cả khi chưa gán prefab
            safeZoneObj = new GameObject("Runtime_VoidSafeZone");
            safeZoneObj.transform.position = safePos;
            var col = safeZoneObj.AddComponent<CircleCollider2D>();
            col.radius = 2.4f;
            col.isTrigger = true;
            safeZoneObj.AddComponent<VoidSafeZone>();
        }

        yield return new WaitForSeconds(collapseWarningDuration);

        if (!_health.IsDead)
        {
            bool playerSafe = VoidSafeZone.ActiveInstance != null && VoidSafeZone.ActiveInstance.IsPlayerInside;
            if (!playerSafe)
            {
                GameObject p = GameObject.FindGameObjectWithTag("Player");
                PlayerHealth ph = p != null ? p.GetComponent<PlayerHealth>() : null;
                if (ph != null)
                {
                    Debug.Log("<color=red>[Malakor] Player caught outside Safe Zone! Taking Void Collapse damage!</color>");
                    ph.TakeDamage(collapseDamage, ignoreIFrames: true);
                }
            }
            else
            {
                Debug.Log("<color=green>[Malakor] Player shielded inside Safe Zone!</color>");
            }
        }

        if (safeZoneObj != null)
            Destroy(safeZoneObj, 0.4f);

        yield return new WaitForSeconds(0.8f);
        FinishAction();
    }

    private void SetAlpha(float alpha)
    {
        if (_sprite == null) return;
        Color c = _sprite.color;
        c.a = alpha;
        _sprite.color = c;
    }

    private void FinishAction()
    {
        _isActionInProgress = false;
        _nextActionTime = Time.time + attackInterval;
        _controller?.SwitchStateToChase();
    }
}
