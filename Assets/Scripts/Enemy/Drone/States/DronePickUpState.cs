using UnityEngine;

/// The drones descend to the CarriableObject and pick it up.
/// Transitions to DroneReturnState after grabbing it.
public class DronePickUpState : DroneState{
    [Header("State References")]
    [SerializeField] private DroneReturnState returnState;
    [SerializeField] private DroneIdleState idleState;

    [Header("Pickup Settings")]
    [Tooltip("How close the drone must be vertically to the object to grab it.")]
    public float pickupReachDistance = 1.5f;

    void Awake(){
        if (returnState == null) returnState = GetComponent<DroneReturnState>();
        if (idleState == null) idleState = GetComponent<DroneIdleState>();
    }

    public override DroneState Tick(DroneController drone){
        if (drone.assignedTarget == null){
            drone.ClearAssignment();
            return idleState;
        }

        // Descend toward the object
        Vector3 pickupPos = drone.assignedTarget.transform.position + Vector3.up * pickupReachDistance;
        bool closeEnough = drone.MoveToward(pickupPos);

        if (closeEnough){
            drone.PickUpObject();
            return returnState;
        }

        return this;
    }
}
