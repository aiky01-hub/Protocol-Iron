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

    public void DamageBossBody()
    {
        bossController.isPerformingAction = true;
        bossController.animator.Play("Hit_Front_Center");
    }

    public void DamageBossRightHand() 
    {
        bossController.isPerformingAction = true;
        bossController.animator.CrossFade("Hit_Front_Right", 0f);
    }

    public void DamageBossLeftHand()
    {
        bossController.isPerformingAction = true;
        bossController.animator.CrossFade("Hit_Front_Left", 0f);
    }

    public void DamageBossRightLeg()
    {

    }

    public void DamageBossLeftLeg()
    {

    }
}
