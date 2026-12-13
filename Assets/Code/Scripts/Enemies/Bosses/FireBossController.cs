using System.Collections;
using UnityEngine;

/// <summary>
/// Boss Monstrosity (Fire Beast — Map 4 Fire Realm).
/// - Phase 1: Charge Attack (lao húc xuyên đấu trường) + Flame Barrage (bắn cầu lửa).
/// - Phase 2 (< 50% HP): Enraged — AoE Magma Nova (nổ lửa diện rộng quanh Boss) + tốc độ lao nhanh hơn.
/// - Hỗ trợ Void Variant cho Map 6 Boss Rush.
/// </summary>
public class FireBossController : MonoBehaviour
{
    [Header("Stats & Phase")]
    public float phase2Threshold = 0.5f;
    public bool isVoidVariant = false;

    [Header("Attack Timing")]
    public float attackInterval = 2.6f;
    public Transform firePoint;

    [Header("Skill 1: Charge Attack")]
    public float chargeTelegraphTime = 0.85f;
    public float chargeSpeed = 16f;
    public float chargeDuration = 0.75f;
    public float chargeHitRadius = 1.6f;
    public int chargeDamage = 25;

    [Header("Skill 2: AoE Magma Explosion")]
    public float novaTelegraphTime = 1.2f;
    public float novaRadius = 4.2f;
    public int novaDamage = 32;
    public GameObject novaExplosionVfxPrefab;

    [Header("Skill 3: Flame Barrage")]
    public GameObject fireballPrefab;
    public int fireballDamage = 18;
    public float fireballSpeed = 10f;

    public int CurrentPhase => _isPhase2 ? 2 : 1;

    private bool _isPhase2;
    private bool _isActionInProgress;
    private float _nextActionTime;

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
        if (_health != null)
        {
            _health.superArmor = true;
            _health.immuneToKnockback = true;
            if (isVoidVariant) ApplyVoidVariantModifiers();
        }
        _nextActionTime = Time.time + 1.5f;
    }

    public void ApplyVoidVariantModifiers()
    {
        isVoidVariant = true;
        if (_health != null)
        {
            int baseMax = _health.data != null ? _health.data.maxHP : 650;
            _health.OverrideMaxHP(Mathf.RoundToInt(baseMax * 0.7f));
        }
        attackInterval *= 0.6f;
        chargeSpeed *= 1.2f;
        chargeTelegraphTime *= 0.7f;
        if (_sprite != null)
            _sprite.color = new Color(0.75f, 0.25f, 0.95f, 1f);
    }

    void Update()
    {
        if (_health == null || _health.IsDead) return;

        CheckPhase();

        if (!_isActionInProgress && Time.time >= _nextActionTime)
        {
            ChooseAction();
        }
    }

    private void CheckPhase()
    {
        if (!_isPhase2 && _health.HealthRatio <= phase2Threshold)
        {
            _isPhase2 = true;
            attackInterval *= 0.78f;
            chargeSpeed *= 1.15f;
            Debug.Log("<color=orange>[Monstrosity] Phase 2 — Magma Overdrive!</color>");
            if (_sprite != null && !isVoidVariant)
                _sprite.color = new Color(1f, 0.42f, 0.25f, 1f);
        }
    }

    private void ChooseAction()
    {
        Transform target = GetTarget();
        if (target == null) return;

        _controller?.Movement?.FaceDirection(target.position.x - transform.position.x);
        float dist = Vector2.Distance(transform.position, target.position);

        if (_isPhase2 && dist <= novaRadius * 0.85f && Random.value < 0.55f)
        {
            StartCoroutine(SkillMagmaNova());
            return;
        }

        float roll = Random.value;
        if (roll < 0.45f)
            StartCoroutine(SkillChargeAttack(target));
        else if (roll < 0.75f || fireballPrefab == null)
            StartCoroutine(SkillMagmaNova());
        else
            StartCoroutine(SkillFlameBarrage(target));
    }

    private Transform GetTarget()
    {
        if (_controller != null && _controller.DetectSensor != null && _controller.DetectSensor.HasTarget)
            return _controller.DetectSensor.Target;

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        return p != null ? p.transform : null;
    }

    private IEnumerator SkillChargeAttack(Transform target)
    {
        _isActionInProgress = true;
        _controller?.SwitchStateToAttack();
        _controller?.Movement?.Stop();

        float dirX = target != null ? Mathf.Sign(target.position.x - transform.position.x) : 1f;
        if (dirX == 0f) dirX = 1f;
        _controller?.Movement?.FaceDirection(dirX);

        Color originalColor = _sprite != null ? _sprite.color : Color.white;
        if (_sprite != null) _sprite.color = Color.red;

        yield return new WaitForSeconds(chargeTelegraphTime);

        if (_sprite != null) _sprite.color = originalColor;
        if (_health.IsDead) yield break;

        if (_anim) _anim.SetTrigger("Attack");

        float elapsed = 0f;
        bool hasHitPlayer = false;
        while (elapsed < chargeDuration && !_health.IsDead)
        {
            if (_rb != null)
                _rb.linearVelocity = new Vector2(dirX * chargeSpeed, _rb.linearVelocity.y);

            if (!hasHitPlayer)
            {
                Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, chargeHitRadius);
                foreach (var hit in hits)
                {
                    if (!hit.CompareTag("Player")) continue;
                    PlayerHealth ph = hit.GetComponentInParent<PlayerHealth>();
                    if (ph != null)
                    {
                        ph.TakeDamage(chargeDamage);
                        hasHitPlayer = true;
                        break;
                    }
                }
            }

            elapsed += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        if (_rb != null)
            _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);

        // Nếu đang Phase 2, kết thúc cú húc bằng một vụ nổ nhỏ
        if (_isPhase2 && !_health.IsDead)
        {
            TriggerExplosionDamage(novaRadius * 0.65f, Mathf.RoundToInt(novaDamage * 0.7f));
        }

        yield return new WaitForSeconds(0.55f);
        FinishAction();
    }

    private IEnumerator SkillMagmaNova()
    {
        _isActionInProgress = true;
        _controller?.SwitchStateToAttack();
        _controller?.Movement?.Stop();

        Color originalColor = _sprite != null ? _sprite.color : Color.white;
        if (_sprite != null) _sprite.color = new Color(1f, 0.75f, 0.1f, 1f);

        yield return new WaitForSeconds(novaTelegraphTime);

        if (_sprite != null) _sprite.color = originalColor;
        if (_health.IsDead) yield break;

        if (_anim) _anim.SetTrigger("Attack");
        TriggerExplosionDamage(novaRadius, novaDamage);

        yield return new WaitForSeconds(0.75f);
        FinishAction();
    }

    private void TriggerExplosionDamage(float radius, int dmg)
    {
        if (novaExplosionVfxPrefab != null)
        {
            GameObject vfx = Instantiate(novaExplosionVfxPrefab, transform.position, Quaternion.identity);
            Destroy(vfx, 1.5f);
        }

        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, radius);
        foreach (var hit in hits)
        {
            if (!hit.CompareTag("Player")) continue;
            PlayerHealth ph = hit.GetComponentInParent<PlayerHealth>();
            if (ph != null)
            {
                ph.TakeDamage(dmg);
                break;
            }
        }
    }

    private IEnumerator SkillFlameBarrage(Transform target)
    {
        _isActionInProgress = true;
        _controller?.SwitchStateToAttack();
        _controller?.Movement?.Stop();

        if (_anim) _anim.SetTrigger("Attack");
        yield return new WaitForSeconds(0.4f);

        if (!_health.IsDead && fireballPrefab != null && target != null)
        {
            Vector3 origin = firePoint != null ? firePoint.position : transform.position;
            Vector2 baseDir = ((Vector2)(target.position - origin)).normalized;

            int count = _isPhase2 ? 5 : 3;
            float spread = 14f;
            float start = -(count - 1) * 0.5f * spread;

            for (int i = 0; i < count; i++)
            {
                Vector2 dir = Quaternion.Euler(0f, 0f, start + i * spread) * baseDir;
                GameObject obj = Instantiate(fireballPrefab, origin, Quaternion.identity);
                if (obj.TryGetComponent(out Projectile2D proj))
                {
                    proj.Setup(fireballDamage, fireballSpeed, LayerMask.GetMask("Environment", "Ground"));
                    proj.Fire(dir);
                }
                else if (obj.TryGetComponent(out Rigidbody2D rb))
                {
                    rb.linearVelocity = dir * fireballSpeed;
                    Destroy(obj, 4f);
                }
            }
        }

        yield return new WaitForSeconds(0.6f);
        FinishAction();
    }

    private void FinishAction()
    {
        _isActionInProgress = false;
        _nextActionTime = Time.time + attackInterval;
        _controller?.SwitchStateToChase();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.3f, 0f, 0.45f);
        Gizmos.DrawWireSphere(transform.position, novaRadius);
    }
}
