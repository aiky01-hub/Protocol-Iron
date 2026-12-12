using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "A.I/Actions/Boss Attack Actions")]
public class BossAttackAction : ScriptableObject
{
    [Header("Attack Animation")]
    public string attackAnimation;

    [Header("Attack Cooldown")]
    public float attackCooldown = 5f;

    [Header("Attack Angles & Distances")]
    public float maximumAttackAngle = 20f;
    public float minimumAttackAngle = -20f;
    public float maximumAttackDistance = 10f;
    public float minimumAttackDistance = 9f; 
}
 