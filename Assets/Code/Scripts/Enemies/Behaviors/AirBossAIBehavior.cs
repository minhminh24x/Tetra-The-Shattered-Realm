using UnityEngine;

[CreateAssetMenu(fileName = "AirBossBehavior", menuName = "Game/AI/Air Boss Behavior (Sanctyrix)")]
public class AirBossAIBehavior : EnemyAIBehavior
{
    public override void Execute(EnemyController controller)
    {
        var bossCtrl = controller.GetComponent<AirBossController>();
        if (bossCtrl == null)
            controller.gameObject.AddComponent<AirBossController>();
    }
}
