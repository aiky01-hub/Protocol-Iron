using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossEffectsManager : MonoBehaviour
{
    BossController bossController;

    private void Awake()
    {
        bossController = GetComponent<BossController>();
    }

    public void DamageBossBody(int damage)
    {
        if (!bossController.isDead)
        {
            bossController.isPerformingAction = true;
            bossController.animator.Play("Hit_Front_Center");
            bossController.bossStatManager.DealDamage(damage);
        }
    }

    public void DamageBossRightHand(int damage)
    {
        if (!bossController.isDead)
        {
            bossController.isPerformingAction = true;
            bossController.animator.CrossFade("Hit_Front_Right", 0f);
            bossController.bossStatManager.DealHandDamage(false, damage);
        }
    }

    public void DamageBossLeftHand(int damage)
    {
        if (!bossController.isDead)
        {
            bossController.isPerformingAction = true;
            bossController.animator.CrossFade("Hit_Front_Left", 0f);
            bossController.bossStatManager.DealHandDamage(true, damage);
        }
    }

    public void DamageBossRightLeg(int damage)
    {
        if (!bossController.isDead)
        {
            bossController.isPerformingAction = true;
            bossController.animator.CrossFade("Hit_Front_Right", 0f);
            bossController.bossStatManager.DealLegDamage(false, damage);
        }
    }

    public void DamageBossLeftLeg(int damage)
    {
        if (!bossController.isDead)
        {
            bossController.isPerformingAction = true;
            bossController.animator.CrossFade("Hit_Front_Left", 0f);
            bossController.bossStatManager.DealLegDamage(true, damage);
        }
    }
}
