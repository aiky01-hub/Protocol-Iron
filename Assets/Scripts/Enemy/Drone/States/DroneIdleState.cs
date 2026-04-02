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

        // STore drone return point
        if (!homeSet){
            homePosition = drone.transform.position;
            homeSet = true;
        }

        // if a limb has been assigned, go pick it up(highest priority)
        if (drone.assignedTarget != null){
            return moveToTargetState;
        }

        // if a player attack target exists and they are within range, switch to attack mode
        if (drone.attackTarget != null && attackState != null){
            float dist = Vector3.Distance(drone.transform.position, drone.attackTarget.position);
            if (dist <= 40f)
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
        if (drone.droneRigidbody == null) return;
        float bobVelocity = Mathf.Cos(Time.time * drone.hoverBobFrequency)
                            * drone.hoverBobAmplitude
                            * drone.hoverBobFrequency;
        // Kill horizontal drift, apply only vertical bob
        Vector3 vel = drone.droneRigidbody.velocity;
        vel.x = 0f;
        vel.z = 0f;
        vel.y = bobVelocity;
        drone.droneRigidbody.velocity = vel;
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
