using UnityEngine;

public class DroneMoveToTargetState : DroneState{
    [Header("State References")]
    [SerializeField] private DronePickUpState pickUpState;
    [SerializeField] private DroneIdleState idleState;

    void Awake(){
        if (pickUpState == null) pickUpState = GetComponent<DronePickUpState>();
        if (idleState == null) idleState = GetComponent<DroneIdleState>();
    }

    public override DroneState Tick(DroneController drone){
        Debug.Log($"[DroneMoveToTargetState] {drone.gameObject.name} Tick: assignedTarget={drone.assignedTarget}");
        // if target lost, go back to idle
        if (drone.assignedTarget == null){
            drone.ClearAssignment();
            return idleState;
        }

        // If already picked up
        if (drone.assignedTarget.isBeingCarried){
            drone.ClearAssignment();
            return idleState;
        }

        Vector3 targetPos = drone.assignedTarget.transform.position
                            + Vector3.up * drone.hoverHeight;

        bool arrived = drone.MoveToward(targetPos);

        if (arrived){
            return pickUpState;
        }

        return this;
    }
}
