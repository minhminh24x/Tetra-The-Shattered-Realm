using System.Collections;
using UnityEngine;

/// <summary>
/// Controller cho Boss Rannoch (Earth Titan).
/// Phase 1: Rock Throw (lăn đá) + Ground Smash (đập đất AoE + shockwave).
/// Phase 2 (< 50% HP): Enraged — ném đá đôi, đập đất nhanh hơn, tốc độ di chuyển tăng.
/// Void Variant (Map 6 Boss Rush): 70% HP nhưng tốc độ ra chiêu x2.
/// </summary>
public class EarthBossController : MonoBehaviour
{
    [Header("Stats & Phase")]
    public float phase2Threshold = 0.5f;
    public float phase2SpeedMultiplier = 1.25f;
    public bool isVoidVariant = false;

    [Header("Skills Settings")]
    public float attackInterval = 3.0f;
    public float smashRange = 3.5f;
    public float smashTelegraphTime = 1.2f;
    public float smashDamageRadius = 3.2f;
    public int smashDamage = 25;
    public float rockSpeed = 10f;

    [Header("Prefabs & Points")]
    public GameObject rockPrefab;
    public Transform firePoint;
    public GameObject shockwavePrefab;

    public int CurrentPhase => _isPhase2 ? 2 : 1;

    private bool _isPhase2 = false;
    private EnemyController _controller;
    private EnemyHealth _health;
    private Animator _anim;
    private SpriteRenderer _sprite;
    private bool _isActionInProgress = false;
    private float _nextActionTime = 0f;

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

            if (isVoidVariant)
                ApplyVoidVariantModifiers();
        }

        _nextActionTime = Time.time + 1.5f;
    }

    public void ApplyVoidVariantModifiers()
    {
        isVoidVariant = true;
        if (_health != null)
        {
            int baseMax = _health.data != null ? _health.data.maxHP : 400;
            _health.OverrideMaxHP(Mathf.RoundToInt(baseMax * 0.7f));
        }
        attackInterval *= 0.5f;
        smashTelegraphTime *= 0.65f;
        if (_sprite != null)
            _sprite.color = new Color(0.62f, 0.35f, 0.95f, 1f);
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

    void CheckPhase()
    {
        if (!_isPhase2 && _health.HealthRatio <= phase2Threshold)
        {
            EnterPhase2();
        }
    }

    void EnterPhase2()
    {
        _isPhase2 = true;
        Debug.Log("<color=red>[Rannoch] ENRAGED! Entering Phase 2</color>");

        if (_anim) _anim.SetTrigger("glow");
        if (_controller != null && _controller.Movement != null)
            _controller.Movement.currentSpeed *= phase2SpeedMultiplier;

        attackInterval *= 0.75f;
        if (_sprite != null && !isVoidVariant)
            _sprite.color = new Color(1f, 0.72f, 0.55f, 1f);
    }

    void ChooseAction()
    {
        Transform target = GetTarget();
        if (target == null) return;

        float dist = Vector2.Distance(transform.position, target.position);
        if (_controller != null && _controller.Movement != null)
            _controller.Movement.FaceDirection(target.position.x - transform.position.x);

        if (dist <= smashRange)
        {
            StartCoroutine(SkillGroundSmash());
        }
        else if (Random.value < 0.35f)
        {
            StartCoroutine(SkillGroundSmash());
        }
        else
        {
            StartCoroutine(SkillRockThrow());
        }
    }

    private Transform GetTarget()
    {
        if (_controller != null && _controller.DetectSensor != null && _controller.DetectSensor.HasTarget)
            return _controller.DetectSensor.Target;

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        return p != null ? p.transform : null;
    }

    IEnumerator SkillRockThrow()
    {
        _isActionInProgress = true;
        _controller?.SwitchStateToAttack();
        _controller?.Movement?.Stop();

        int rockCount = _isPhase2 ? 2 : 1;
        for (int i = 0; i < rockCount; i++)
        {
            if (_health.IsDead) yield break;
            if (_anim) _anim.SetTrigger("shoot");

            yield return new WaitForSeconds(0.45f);
            SpawnRock();

            if (i < rockCount - 1)
                yield return new WaitForSeconds(0.4f);
        }

        yield return new WaitForSeconds(0.6f);
        FinishAction();
    }

    private void SpawnRock()
    {
        Transform target = GetTarget();
        if (rockPrefab == null || target == null) return;

        Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position + Vector3.up * 0.5f;
        GameObject rock = Instantiate(rockPrefab, spawnPos, Quaternion.identity);
        Rigidbody2D rrb = rock.GetComponent<Rigidbody2D>();
        if (rrb != null)
        {
            float dirX = Mathf.Sign(target.position.x - spawnPos.x);
            rrb.linearVelocity = new Vector2(dirX * rockSpeed, 0f);
        }
    }

    IEnumerator SkillGroundSmash()
    {
        _isActionInProgress = true;
        _controller?.SwitchStateToAttack();
        _controller?.Movement?.Stop();

        Debug.Log("<color=orange>[Rannoch] Telegraphing Ground Smash!</color>");
        if (_anim) _anim.SetTrigger("Attack");

        // Nhấp nháy cảnh báo trước khi đập đất
        Color baseColor = _sprite != null ? _sprite.color : Color.white;
        if (_sprite != null) _sprite.color = new Color(1f, 0.45f, 0.2f, 1f);

        yield return new WaitForSeconds(smashTelegraphTime);

        if (_sprite != null) _sprite.color = baseColor;
        if (_health.IsDead) yield break;

        // Gây sát thương AoE quanh Boss
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, smashDamageRadius);
        foreach (var hit in hits)
        {
            if (!hit.CompareTag("Player")) continue;
            PlayerHealth ph = hit.GetComponentInParent<PlayerHealth>();
            if (ph != null)
            {
                ph.TakeDamage(smashDamage);
                break;
            }
        }

        // Tạo 2 làn sóng xung kích trái/phải nếu có prefab
        if (shockwavePrefab != null)
        {
            SpawnShockwave(-1f);
            SpawnShockwave(1f);
        }

        yield return new WaitForSeconds(0.8f);
        FinishAction();
    }

    private void SpawnShockwave(float dirX)
    {
        GameObject wave = Instantiate(shockwavePrefab, transform.position + new Vector3(dirX * 1.2f, -0.3f, 0f), Quaternion.identity);
        Rigidbody2D wrb = wave.GetComponent<Rigidbody2D>();
        if (wrb != null)
            wrb.linearVelocity = new Vector2(dirX * (rockSpeed * 0.9f), 0f);
        Destroy(wave, 3f);
    }

    void FinishAction()
    {
        _isActionInProgress = false;
        _nextActionTime = Time.time + attackInterval;
        _controller?.SwitchStateToChase();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.8f, 0.4f, 0.1f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, smashDamageRadius);
    }
}
