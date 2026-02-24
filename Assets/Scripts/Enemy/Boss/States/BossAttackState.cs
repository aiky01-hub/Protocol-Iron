using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossAttackState : BossState
{
    BossPursueState bossPursueState;

    [Header("Boss Attcks")]
    public BossAttackAction[] bossAttackActions;

    [Header("Attacks Performable Right Now")]
    public List<BossAttackAction> potentialAttacks;

    [Header("Current Attack")]
    public BossAttackAction currentAttack;

    [Header("State Flags")]
    public bool hasPerformedAttack;

    void Awake()
    {
        bossPursueState = GetComponent<BossPursueState>();
    }

    public override BossState Tick(BossController bossController)
    {
        bossController.animator.SetFloat("Vertical", 0, 0.2f, Time.deltaTime);

        if (bossController.isPerformingAction)
        {
            bossController.animator.SetFloat("Vertical", 0, 0.2f, Time.deltaTime);
            return this;
        }

        if (!hasPerformedAttack && bossController.attackCooldownTimer >= 0)
        {
            if (currentAttack == null)
            {
                GetNewAttack(bossController);
            }
            else
            {
                AttackTarget(bossController);
            }
        }

        if (hasPerformedAttack)
        {
            ResetStateFlags();
            return bossPursueState;
        }
        else
        {
            return this;
        }
    }

    private void GetNewAttack(BossController bossController)
    {
        Debug.Log("Called");
        for (int i = 0; i < bossAttackActions.Length; i++)
        {
            BossAttackAction bossAttack = bossAttackActions[i];

            if (bossController.distanceFromCurrentTarget <= bossAttack.maximumAttackDistance && bossController.distanceFromCurrentTarget >= bossAttack.minimumAttackDistance)
            {
                Debug.Log("Passed Distance Check");
                if (bossController.viewableAngleFromCurrentTarget <= bossAttack.maximumAttackAngle && bossController.viewableAngleFromCurrentTarget >= bossAttack.minimumAttackAngle)
                {
                    Debug.Log("Passed Angle Check");
                    potentialAttacks.Add(bossAttack);
                }
            }
        }

        int randomValue = Random.Range(0, potentialAttacks.Count);

        if (potentialAttacks.Count > 0)
        {
            currentAttack = potentialAttacks[randomValue];
            potentialAttacks.Clear();
        }
    }

    private void AttackTarget(BossController bossController)
    {
        if (currentAttack != null)
        {
            hasPerformedAttack = true;
            bossController.attackCooldownTimer = currentAttack.attackCooldown;
            bossController.bossAnimationManager.PlayTargetAttackAnimation(currentAttack.attackAnimation);
        }
        else
        {
            Debug.LogWarning("Warning: Boss is attemping to attack but has no attack");
        }
    }

    private void ResetStateFlags()
    {
        hasPerformedAttack = false;
    }
}
