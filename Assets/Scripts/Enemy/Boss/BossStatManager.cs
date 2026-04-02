using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossStatManager : MonoBehaviour
{
    BossController bossController;

    [Header("Overall Health")]
    public int overallHealth = 100;

    [Header("Upper Body")]
    public int leftHandHealth = 10;
    public int rightHandHealth = 10;

    [Header("Lower Body")]
    public int leftLegHealth = 10;
    public int rightLegHealth = 10;

    void Awake()
    {
        bossController = GetComponent<BossController>();
    }

    public void DealDamage(int damage)
    {
        overallHealth = overallHealth - damage;
        CheckForDeath();
    }

    public void DealLegDamage(bool leftLegDamage, int damage)
    {
        if (leftLegDamage)
        {
            leftLegHealth -= damage;
        }
        else
        {
            rightLegHealth -= damage;
        }
        overallHealth -= damage;
        CheckForDeath();
    }

    public void DealHandDamage(bool leftHandDamage, int damage)
    {
        if (leftHandDamage)
        {
            leftHandHealth -= damage;
        }
        else
        {
            rightHandHealth -= damage;
        }
        overallHealth -= damage;
        CheckForDeath();
    }

    private void CheckForDeath()
    {
        if (overallHealth <= 0)
        {
            overallHealth = 0;
            bossController.isDead = true;
            bossController.isPerformingAction = true;
            bossController.bossAnimationManager.PlayTargetActionAnimation("Death");
        }
    }
}
