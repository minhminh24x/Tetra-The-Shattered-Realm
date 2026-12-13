using System.Collections;
using UnityEngine;

/// <summary>
/// Boss Sanctyrix (Air Angel — Map 5 Air Realm).
/// - Bay lơ lửng (gravityScale = 0), di chuyển theo điểm neo hoặc lượn trên không quanh Player.
/// - Phase 1: Bắn lốc xoáy (Tornado) + Lao bổ nhào (Swoop Dive).
/// - Phase 2 (< 50% HP): Tempest Barrage (bắn chùm 3-5 lốc xoáy liên hoàn + bổ nhào nhanh hơn).
/// - Hỗ trợ Void Variant cho Map 6 Boss Rush.
/// </summary>
public class AirBossController : MonoBehaviour
{
    [Header("Stats & Phase")]
    public float phase2Threshold = 0.5f;
    public bool isVoidVariant = false;

    [Header("Flying Movement")]
    public float hoverSpeed = 5f;
    public float hoverHeightOffset = 4.2f;
    public float hoverHorizontalRange = 5.0f;
    public Transform[] aerialWaypoints;

    [Header("Attack Settings")]
    public float attackInterval = 2.6f;
    public Transform firePoint;

    [Header("Skill 1: Tornado Barrage")]
    public GameObject tornadoPrefab;
    public int tornadoDamage = 18;
    public float tornadoSpeed = 9f;

    [Header("Skill 2: Swoop Dive")]
    public float swoopTelegraphTime = 0.7f;
    public float swoopSpeed = 18f;
    public float swoopHitRadius = 1.6f;
    public int swoopDamage = 26;

    public int CurrentPhase => _isPhase2 ? 2 : 1;

    private bool _isPhase2;
    private bool _isActionInProgress;
    private float _nextActionTime;
    private Vector3 _originPos;
    private int _waypointIndex;

    private EnemyController _controller;
    private EnemyHealth _health;
    private Rigidbody2D _rb;
    private Animator _anim;
    private SpriteRenderer _sprite;

    void Awake()
    {
        _controller = GetComponent<EnemyController>();
        _health = GetComponent<EnemyHealth>();
        _rb = GetComponent<Rigidbody2D>();
        _anim = GetComponentInChildren<Animator>();
        _sprite = GetComponentInChildren<SpriteRenderer>();
    }

    void Start()
    {
        _originPos = transform.position;

        if (_rb != null)
            _rb.gravityScale = 0f;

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
            int baseMax = _health.data != null ? _health.data.maxHP : 750;
            _health.OverrideMaxHP(Mathf.RoundToInt(baseMax * 0.7f));
        }
        attackInterval *= 0.6f;
        hoverSpeed *= 1.3f;
        swoopSpeed *= 1.2f;
        if (_sprite != null)
            _sprite.color = new Color(0.6f, 0.35f, 1f, 1f);
    }

    void Update()
    {
        if (_health == null || _health.IsDead) return;

        CheckPhase();

        if (!_isActionInProgress)
        {
            HoverMovement();
            if (Time.time >= _nextActionTime)
                ChooseAction();
        }
    }

    private void CheckPhase()
    {
        if (!_isPhase2 && _health.HealthRatio <= phase2Threshold)
        {
            _isPhase2 = true;
            attackInterval *= 0.75f;
            hoverSpeed *= 1.25f;
            Debug.Log("<color=green>[Sanctyrix] Phase 2 — Tempest Awakening!</color>");
            if (_sprite != null && !isVoidVariant)
                _sprite.color = new Color(0.65f, 1f, 0.85f, 1f);
        }
    }

    private void HoverMovement()
    {
        Transform target = GetTarget();
        Vector2 dest;

        if (aerialWaypoints != null && aerialWaypoints.Length > 0)
        {
            Transform wp = aerialWaypoints[_waypointIndex % aerialWaypoints.Length];
            dest = wp.position;
            if (Vector2.Distance(transform.position, dest) < 0.6f)
                _waypointIndex = (_waypointIndex + 1) % aerialWaypoints.Length;
        }
        else if (target != null)
        {
            float oscX = Mathf.Sin(Time.time * 1.4f) * hoverHorizontalRange;
            float oscY = Mathf.Cos(Time.time * 2.1f) * 0.8f;
            dest = new Vector2(target.position.x + oscX, target.position.y + hoverHeightOffset + oscY);
        }
        else
        {
            dest = _originPos + new Vector3(Mathf.Sin(Time.time) * 3f, Mathf.Cos(Time.time * 1.5f) * 0.6f, 0f);
        }

        Vector2 next = Vector2.MoveTowards(transform.position, dest, hoverSpeed * Time.deltaTime);
        transform.position = next;

        if (target != null)
            _controller?.Movement?.FaceDirection(target.position.x - transform.position.x);
    }

    private void ChooseAction()
    {
        Transform target = GetTarget();
        if (target == null) return;

        if (Random.value < 0.58f && tornadoPrefab != null)
            StartCoroutine(SkillTornadoBarrage(target));
        else
            StartCoroutine(SkillSwoopDive(target));
    }

    private Transform GetTarget()
    {
        if (_controller != null && _controller.DetectSensor != null && _controller.DetectSensor.HasTarget)
            return _controller.DetectSensor.Target;

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        return p != null ? p.transform : null;
    }

    private IEnumerator SkillTornadoBarrage(Transform target)
    {
        _isActionInProgress = true;
        _controller?.SwitchStateToAttack();
        if (_rb != null) _rb.linearVelocity = Vector2.zero;

        if (_anim) _anim.SetTrigger("Attack");
        yield return new WaitForSeconds(0.4f);

        if (!_health.IsDead && tornadoPrefab != null && target != null)
        {
            Vector3 origin = firePoint != null ? firePoint.position : transform.position;
            Vector2 baseDir = ((Vector2)(target.position - origin)).normalized;

            int count = _isPhase2 ? 4 : 2;
            float spread = 15f;
            float start = -(count - 1) * 0.5f * spread;

            for (int i = 0; i < count; i++)
            {
                Vector2 dir = Quaternion.Euler(0f, 0f, start + i * spread) * baseDir;
                GameObject t = Instantiate(tornadoPrefab, origin, Quaternion.identity);
                if (t.TryGetComponent(out TornadoProjectile tp))
                {
                    tp.Initialize(dir, tornadoDamage, tornadoSpeed);
                }
                else if (t.TryGetComponent(out Rigidbody2D trb))
                {
                    trb.linearVelocity = dir * tornadoSpeed;
                    Destroy(t, 4f);
                }
            }
        }

        yield return new WaitForSeconds(0.6f);
        FinishAction();
    }

    private IEnumerator SkillSwoopDive(Transform target)
    {
        _isActionInProgress = true;
        _controller?.SwitchStateToAttack();
        if (_rb != null) _rb.linearVelocity = Vector2.zero;

        Vector3 startHoverPos = transform.position;
        Vector3 diveTarget = target != null ? target.position : startHoverPos + Vector3.down * 4f;

        Color baseColor = _sprite != null ? _sprite.color : Color.white;
        if (_sprite != null) _sprite.color = new Color(0.3f, 1f, 0.9f, 1f);

        yield return new WaitForSeconds(swoopTelegraphTime);

        if (_sprite != null) _sprite.color = baseColor;
        if (_health.IsDead) yield break;

        if (_anim) _anim.SetTrigger("Attack");

        bool hitPlayer = false;
        float diveTimer = 0f;
        while (Vector2.Distance(transform.position, diveTarget) > 0.45f && diveTimer < 1.2f && !_health.IsDead)
        {
            transform.position = Vector2.MoveTowards(transform.position, diveTarget, swoopSpeed * Time.deltaTime);

            if (!hitPlayer)
            {
                Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, swoopHitRadius);
                foreach (var hit in hits)
                {
                    if (!hit.CompareTag("Player")) continue;
                    PlayerHealth ph = hit.GetComponentInParent<PlayerHealth>();
                    if (ph != null)
                    {
                        ph.TakeDamage(swoopDamage);
                        hitPlayer = true;
                        break;
                    }
                }
            }

            diveTimer += Time.deltaTime;
            yield return null;
        }

        // Bay trở lên độ cao an toàn
        float returnTimer = 0f;
        Vector3 riseTarget = new Vector3(transform.position.x, startHoverPos.y, transform.position.z);
        while (Vector2.Distance(transform.position, riseTarget) > 0.4f && returnTimer < 1.0f && !_health.IsDead)
        {
            transform.position = Vector2.MoveTowards(transform.position, riseTarget, hoverSpeed * 1.4f * Time.deltaTime);
            returnTimer += Time.deltaTime;
            yield return null;
        }

        FinishAction();
    }

    private void FinishAction()
    {
        _isActionInProgress = false;
        _nextActionTime = Time.time + attackInterval;
        _controller?.SwitchStateToChase();
    }
}
