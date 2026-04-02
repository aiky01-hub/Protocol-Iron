using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossIdleState : BossState
{
    BossPursueState bossPursuteState;

    [Header("Detection Layer")]
    [SerializeField] LayerMask detectionLayer;

    [Header("Detection Radius")]
    [SerializeField] float detectionRadius = 10;

    [SerializeField] LayerMask ignoreMaskForDetection;


    [Header("Detection Angle Radius")]
    [SerializeField] float minimumDetectionRadiusAngle = -35f;
    [SerializeField] float maximumDetectionRadiusAngle = 35f;

    void Awake()
    {
        bossPursuteState = GetComponent<BossPursueState>();
    }

    public override BossState Tick(BossController bossController)
    {
        if (bossController.currentTarget != null)
        {
            return bossPursuteState;
        }
        else
        {
            FindATargetViaLineOfSight(bossController);
            return this;
        }
    }

    private void FindATargetViaLineOfSight(BossController bossController)
    {
        Collider[] colliders = Physics.OverlapSphere(transform.position, detectionRadius, detectionLayer);
        for (int i = 0; i < colliders.Length; i++)
        {
            FirstPersonController player = colliders[i].transform.GetComponent<FirstPersonController>();

            if (player != null)
            {
                Vector3 targetDirection = transform.position - player.transform.position;
                float viewableAngle = Vector3.Angle(targetDirection, transform.forward);
                if (viewableAngle > minimumDetectionRadiusAngle && viewableAngle < maximumDetectionRadiusAngle)
                {
                    RaycastHit hit;
                    float bossHeight = 10f;
                    Vector3 playerStartPoint = new Vector3(player.transform.position.x, player.transform.position.y, player.transform.position.z);
                    Vector3 bossStartPoint = new Vector3(transform.position.x, bossHeight, transform.position.z);
                    if (Physics.Linecast(playerStartPoint, bossStartPoint, out hit, ignoreMaskForDetection))
                    {
                        Debug.DrawLine(playerStartPoint, bossStartPoint, Color.yellow);
                    }
                    else
                    {
                        bossController.currentTarget = player;
                    }
                }
            }
        }
    }
}
