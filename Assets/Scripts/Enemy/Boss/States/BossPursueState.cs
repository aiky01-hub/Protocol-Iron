using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossPursueState : BossState
{
    BossAttackState bossAttackState;

    void Awake()
    {
        bossAttackState = GetComponent<BossAttackState>();
    }

    public override BossState Tick(BossController bossController)
    {
        if (bossController.isPerformingAction)
        {
            bossController.animator.SetFloat("Vertical", 0, 0.2f, Time.deltaTime);
            return this;
        }
        
        MoveTowardsCurrentTarget(bossController);
        RotateTowardsTarget(bossController);
        if (bossController.distanceFromCurrentTarget <= bossController.maximumAttackDistance)
        {
            bossController.bossNavMeshAgent.enabled = false;
            return bossAttackState;
        }
        else
        {
            return this;
        }
    }

    private void MoveTowardsCurrentTarget(BossController bossController)
    {
        bossController.animator.SetFloat("Vertical", 1, 0.2f, Time.deltaTime);
    }

    private void RotateTowardsTarget(BossController bossController)
    {
        bossController.bossNavMeshAgent.enabled = true;
        bossController.bossNavMeshAgent.SetDestination(bossController.currentTarget.transform.position);
        bossController.transform.rotation = Quaternion.Slerp(bossController.transform.rotation, bossController.bossNavMeshAgent.transform.rotation, bossController.rotationSpeed / Time.deltaTime);
    }
}
