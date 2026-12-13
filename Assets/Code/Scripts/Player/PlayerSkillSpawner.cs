using UnityEngine;

public class PlayerSkillSpawner : MonoBehaviour
{
    public Transform firePoint;

    public GameObject fireSkill;
    public GameObject crescentCross;
    public GameObject flameCrescent;

    private PlayerCombat combat;
    private PlayerStats stats;
    private PlayerMovement movement;

    void Awake()
    {
        combat = GetComponent<PlayerCombat>();
        stats = GetComponent<PlayerStats>();
        movement = GetComponent<PlayerMovement>();
    }

    // GỌI BẰNG ANIMATION EVENT
    public void SpawnSkill()
    {
        if (combat == null || firePoint == null) return;

        GameObject prefab = null;
        switch (combat.currentAttackMode)
        {
            case AttackMode.FireSkill:
                prefab = fireSkill;
                break;
            case AttackMode.CrescentCross:
                prefab = crescentCross;
                break;
            case AttackMode.FlameCrescent:
                prefab = flameCrescent;
                break;
            case AttackMode.Normal:
            default:
                return;
        }

        if (prefab == null) return;

        GameObject spawned = Instantiate(prefab, firePoint.position, firePoint.rotation);
        float dirX = movement != null ? movement.FacingDirection : Mathf.Sign(transform.localScale.x);
        int totalInt = stats != null ? (stats.baseINT + stats.extraINT) : 50;
        int magicDmg = Mathf.Max(20, Mathf.RoundToInt(totalInt * 0.8f));
        bool isCrit = stats != null && Random.value < stats.critRate;
        if (isCrit) magicDmg = Mathf.RoundToInt(magicDmg * 1.5f);

        if (spawned.TryGetComponent(out SkillProjectile proj))
            proj.Initialize(new Vector2(dirX, 0f), magicDmg, isCrit);
        else if (spawned.TryGetComponent(out SkillSlash slash))
            slash.Initialize(magicDmg, isCrit);
    }

    public void ResetAttackMode()
    {
        if (combat != null)
            combat.currentAttackMode = AttackMode.Normal;
    }
}
