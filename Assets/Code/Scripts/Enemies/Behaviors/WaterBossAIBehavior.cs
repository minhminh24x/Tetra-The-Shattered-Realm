using UnityEngine;

[CreateAssetMenu(fileName = "WaterBossBehavior", menuName = "Game/AI/Water Boss Behavior (Scylla)")]
public class WaterBossAIBehavior : EnemyAIBehavior
{
    public override void Execute(EnemyController controller)
    {
        var bossCtrl = controller.GetComponent<WaterBossController>();
        if (bossCtrl == null)
            controller.gameObject.AddComponent<WaterBossController>();
    }
}
