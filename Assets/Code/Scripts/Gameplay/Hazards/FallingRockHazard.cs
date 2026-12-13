using System.Collections;
using UnityEngine;

/// <summary>
/// Bẫy đá rơi trong Map 2 (Earth Realm — Collapsing Mines).
/// Khi Player đi vào vùng kích hoạt, đá rung cảnh báo rồi rơi xuống gây sát thương.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class FallingRockHazard : MonoBehaviour
{
    public GameObject rockObject;
    public float warningDuration = 0.6f;
    public float shakeIntensity = 0.08f;
    public float fallGravityScale = 3.5f;
    public int damage = 20;
    public float respawnDelay = 6f;

    private Vector3 _initialRockPos;
    private Rigidbody2D _rockRb;
    private bool _triggered;

    void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;

        if (rockObject == null) rockObject = gameObject;
        _initialRockPos = rockObject.transform.position;
        _rockRb = rockObject.GetComponent<Rigidbody2D>();
        if (_rockRb != null)
        {
            _rockRb.bodyType = RigidbodyType2D.Kinematic;
            _rockRb.gravityScale = 0f;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (_triggered || !other.CompareTag("Player")) return;
        StartCoroutine(FallRoutine());
    }

    private IEnumerator FallRoutine()
    {
        _triggered = true;
        float elapsed = 0f;

        // Rung cảnh báo
        while (elapsed < warningDuration)
        {
            if (rockObject != null)
            {
                rockObject.transform.position = _initialRockPos + (Vector3)(Random.insideUnitCircle * shakeIntensity);
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (rockObject != null)
        {
            rockObject.transform.position = _initialRockPos;
            if (_rockRb != null)
            {
                _rockRb.bodyType = RigidbodyType2D.Dynamic;
                _rockRb.gravityScale = fallGravityScale;
            }
        }

        yield return new WaitForSeconds(respawnDelay);

        // Reset đá về vị trí ban đầu
        if (rockObject != null)
        {
            if (_rockRb != null)
            {
                _rockRb.linearVelocity = Vector2.zero;
                _rockRb.angularVelocity = 0f;
                _rockRb.bodyType = RigidbodyType2D.Kinematic;
                _rockRb.gravityScale = 0f;
            }
            rockObject.transform.position = _initialRockPos;
            rockObject.transform.rotation = Quaternion.identity;
            rockObject.SetActive(true);
        }

        _triggered = false;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (!_triggered) return;
        if (collision.collider.CompareTag("Player"))
        {
            collision.collider.GetComponentInParent<PlayerHealth>()?.TakeDamage(damage);
        }
    }
}
