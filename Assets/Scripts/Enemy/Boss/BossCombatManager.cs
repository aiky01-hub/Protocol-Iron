using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossCombatManager : MonoBehaviour
{
    [SerializeField] BossHeadRamCollider headRamCollider;

    public void OpenHeadRamCollider()
    {
        headRamCollider.headRamCollider.enabled = true;
    }

    public void CloseHeadRamCollider()
    {
        headRamCollider.headRamCollider.enabled = false;
    }
}
