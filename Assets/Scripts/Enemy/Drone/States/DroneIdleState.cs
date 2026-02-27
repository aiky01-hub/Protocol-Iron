using UnityEngine;

public class DroneIdleState : DroneState{
    [Header("State References")]
    [SerializeField] private DroneMoveToTargetState moveToTargetState;
    [SerializeField] private DroneAttackState attackState;

    [Header("Hover Patrol (optional)")]
    [Tooltip("If set, the drone will slowly orbit this point while idle.")]
    public Transform patrolCenter;

    [Tooltip("Radius of the idle orbit around patrolCenter.")]
    public float patrolRadius = 3f;

    [Tooltip("Speed of the idle orbit (degrees per second).")]
    public float patrolSpeed = 30f;

    private float orbitAngle;
    private Vector3 homePosition;
    private bool homeSet = false;

    void Awake(){
        if (moveToTargetState == null)
            moveToTargetState = GetComponent<DroneMoveToTargetState>();
        if (attackState == null)
            attackState = GetComponent<DroneAttackState>();
    }

    public override DroneState Tick(DroneController drone){
        Debug.Log($"[DroneIdleState] {drone.gameObject.name} Tick: assignedTarget={drone.assignedTarget} attackTarget={drone.attackTarget} homePos={homePosition}");

        // STore drone return point
        if (!homeSet){
            homePosition = drone.transform.position;
            homeSet = true;
        }

        // if a limb has been assigned, go pick it up(highest priority)
        if (drone.assignedTarget != null){
            return moveToTargetState;
        }

        // if a player attack target exists, switch to attack mode(second priority)
        if (drone.attackTarget != null && attackState != null){
            return attackState;
        }

        float distToHome = Vector3.Distance(drone.transform.position, homePosition);
        if (distToHome > drone.arrivalThreshold){
            drone.MoveToward(homePosition);
        }
        else{
            HoverBob(drone);
        }

        if (patrolCenter != null){
            Orbit(drone);
        }

        return this;
    }

    private void HoverBob(DroneController drone){
        // Gentle vertical bobbing using home Y as the fixed base
        float bob = Mathf.Sin(Time.time * drone.hoverBobFrequency) * drone.hoverBobAmplitude;
        Vector3 pos = drone.transform.position;
        float baseY = patrolCenter != null ? patrolCenter.position.y + drone.hoverHeight : homePosition.y;
        float targetY = baseY + bob;

        pos.y = Mathf.Lerp(pos.y, targetY, 2f * Time.fixedDeltaTime);
        drone.transform.position = pos;
    }

    private void Orbit(DroneController drone){
        orbitAngle += patrolSpeed * Time.fixedDeltaTime;
        if (orbitAngle > 360f) orbitAngle -= 360f;

        float rad = orbitAngle * Mathf.Deg2Rad;
        Vector3 targetPos = patrolCenter.position
                            + new Vector3(Mathf.Cos(rad) * patrolRadius, drone.hoverHeight, Mathf.Sin(rad) * patrolRadius);

        // Keep the bob
        float bob = Mathf.Sin(Time.time * drone.hoverBobFrequency) * drone.hoverBobAmplitude;
        targetPos.y += bob;

        drone.MoveToward(targetPos);
    }
}
