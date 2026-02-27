using UnityEngine;

/// The drones drop the boss' at the reattach point and return to idle.
public class DroneDropOffState : DroneState{
    [Header("State References")]
    [SerializeField] private DroneIdleState idleState;

    void Awake(){
        if (idleState == null) idleState = GetComponent<DroneIdleState>();
    }

    public override DroneState Tick(DroneController drone){
        Debug.Log($"[DroneDropOffState] {drone.gameObject.name} Tick: assignedTarget={drone.assignedTarget}");
        // Only the lead drone physically drops and reattaches the limb
        if (drone.isLeadDrone){
            if (drone.assignedTarget != null && drone.reattachPoint != null){
                // Unparent from drone
                drone.assignedTarget.transform.SetParent(null);

                // Go to the reattach point
                drone.assignedTarget.transform.position = drone.reattachPoint.position;
                drone.assignedTarget.transform.rotation = drone.reattachPoint.rotation;

                // Re-parent to the reattach point so it follows the boss
                drone.assignedTarget.transform.SetParent(drone.reattachPoint);
            }

            // Release the object
            drone.DropObject();
        }

        // Tell manager that drone finished its job
        if (drone.manager != null){
            drone.manager.OnDroneFinishedTask(drone);
        }

        // Clear and return to idle
        drone.ClearAssignment();
        return idleState;
    }
}
