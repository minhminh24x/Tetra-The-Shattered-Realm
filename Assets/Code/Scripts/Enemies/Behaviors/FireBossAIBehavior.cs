using UnityEngine;

[CreateAssetMenu(fileName = "FireBossBehavior", menuName = "Game/AI/Fire Boss Behavior (Monstrosity)")]
public class FireBossAIBehavior : EnemyAIBehavior
{
    public override void Execute(EnemyController controller)
    {
        var bossCtrl = controller.GetComponent<FireBossController>();
        if (bossCtrl == null)
            controller.gameObject.AddComponent<FireBossController>();
    }
}
