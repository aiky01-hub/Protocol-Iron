using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossAnimationManager : MonoBehaviour
{
    BossController bossController;

    private void Awake()
    {
        bossController = GetComponent<BossController>();
    }

    public void PlayTargetAttackAnimation(string attackAnimation)
    {
        bossController.animator.applyRootMotion = true;
        bossController.isPerformingAction = true;
        bossController.animator.CrossFade(attackAnimation, 0.2f);
    }

    public void PlayTargetActionAnimation(string actionAnimation)
    {
        bossController.animator.applyRootMotion = true;
        bossController.isPerformingAction = true;
        bossController.animator.CrossFade(actionAnimation, 0.2f);
    }
}
