using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossAttackState : BossState
{
    public override BossState Tick(BossController bossController)
    {
        Debug.Log("fuck em up");
        bossController.animator.SetFloat("Vertical", 0, 0.2f, Time.deltaTime);
        return this;
    }
}
