using System.Collections;
using UnityEngine;

/// <summary>
/// Cột lửa phun định kỳ (Intermittent Fire Stream) cho Map 4 (Fire Realm).
/// </summary>
public class FirePillarTrap : MonoBehaviour
{
    public GameObject flameVisualObject;
    public Collider2D flameCollider;
    public float startOffset = 0f;
    public float offDuration = 2.2f;
    public float onDuration = 1.8f;
    public int damage = 20;

    private bool _isActive;

    void Start()
    {
        StartCoroutine(PillarCycle());
    }

    private IEnumerator PillarCycle()
    {
        if (startOffset > 0f)
            yield return new WaitForSeconds(startOffset);

        while (true)
        {
            SetFlameActive(false);
            yield return new WaitForSeconds(offDuration);

            SetFlameActive(true);
            yield return new WaitForSeconds(onDuration);
        }
    }

    private void SetFlameActive(bool active)
    {
        _isActive = active;
        if (flameVisualObject != null) flameVisualObject.SetActive(active);
        if (flameCollider != null) flameCollider.enabled = active;
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (!_isActive || !other.CompareTag("Player")) return;
        other.GetComponentInParent<PlayerHealth>()?.TakeDamage(damage);
    }
}
