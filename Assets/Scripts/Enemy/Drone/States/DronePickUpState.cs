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
        Debug.Log($"[DronePickUpState] {drone.gameObject.name} Tick: assignedTarget={drone.assignedTarget}");
        if (drone.assignedTarget == null){
            drone.ClearAssignment();
            return idleState;
        }

        // Escort drones fly near the target but don't physically pick it up
        if (!drone.isLeadDrone){
            Vector3 escortPos = drone.assignedTarget.transform.position + Vector3.up * (pickupReachDistance + 1f);
            bool escortClose = drone.MoveToward(escortPos);
            // Wait for the lead drone to pick it up (object will become carried)
            if (drone.assignedTarget.isBeingCarried){
                return returnState;
            }
            return this;
        }

        // Lead drone: descend toward the object and grab it
        Vector3 pickupPos = drone.assignedTarget.transform.position + Vector3.up * pickupReachDistance;
        bool closeEnough = drone.MoveToward(pickupPos);

        if (closeEnough){
            drone.PickUpObject();
            return returnState;
        }

        return this;
    }
}
