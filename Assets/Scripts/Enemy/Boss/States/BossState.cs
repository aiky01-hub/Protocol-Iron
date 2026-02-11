using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossState : MonoBehaviour
{
    //** Base state class
    public virtual BossState Tick(BossController bossController)
    {
        Debug.Log("Running Base State");
        return this;
    }
}
