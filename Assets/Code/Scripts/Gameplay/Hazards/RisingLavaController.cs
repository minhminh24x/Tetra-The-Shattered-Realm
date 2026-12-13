using UnityEngine;

/// <summary>
/// Cơ chế dung nham dâng lên theo trục Y cho Map 4 (Fire Realm — Magma Peaks).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class RisingLavaController : MonoBehaviour
{
    [Header("Lava Motion")]
    public float riseSpeed = 0.8f;
    public float maxRiseHeight = 12f;
    public bool oscillate = true;
    public float pauseAtPeak = 2f;

    [Header("Damage")]
    public int lavaDamage = 35;
    public bool instantKill = false;

    private Vector3 _startPos;
    private float _pauseTimer;
    private int _direction = 1;

    void Awake()
    {
        _startPos = transform.position;
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    void Update()
    {
        if (_pauseTimer > 0f)
        {
            _pauseTimer -= Time.deltaTime;
            return;
        }

        Vector3 pos = transform.position;
        pos.y += _direction * riseSpeed * Time.deltaTime;

        float topY = _startPos.y + maxRiseHeight;
        if (_direction > 0 && pos.y >= topY)
        {
            pos.y = topY;
            if (oscillate)
            {
                _direction = -1;
                _pauseTimer = pauseAtPeak;
            }
        }
        else if (_direction < 0 && pos.y <= _startPos.y)
        {
            pos.y = _startPos.y;
            _direction = 1;
            _pauseTimer = pauseAtPeak;
        }

        transform.position = pos;
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        PlayerHealth hp = other.GetComponentInParent<PlayerHealth>();
        if (hp == null) return;

        int dmg = instantKill ? 9999 : lavaDamage;
        hp.TakeDamage(dmg, ignoreIFrames: instantKill);
    }
}
