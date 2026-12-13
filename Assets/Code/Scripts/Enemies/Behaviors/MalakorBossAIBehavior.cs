using UnityEngine;

[CreateAssetMenu(fileName = "MalakorBossBehavior", menuName = "Game/AI/Final Boss Behavior (Malakor)")]
public class MalakorBossAIBehavior : EnemyAIBehavior
{
    public override void Execute(EnemyController controller)
    {
        var bossCtrl = controller.GetComponent<MalakorBossController>();
        if (bossCtrl == null)
            controller.gameObject.AddComponent<MalakorBossController>();
    }
}
