using UnityEngine;

/// The drones carry the object back to the reattach point on the boss.
/// Transitions to DroneDropOffState when it arrives.
public class DroneReturnState : DroneState{
    [Header("State References")]
    [SerializeField] private DroneDropOffState dropOffState;
    [SerializeField] private DroneIdleState idleState;

    void Awake(){
        if (dropOffState == null) dropOffState = GetComponent<DroneDropOffState>();
        if (idleState == null) idleState = GetComponent<DroneIdleState>();
    }

    public override DroneState Tick(DroneController drone){
        Debug.Log($"[DroneReturnState] {drone.gameObject.name} Tick: assignedTarget={drone.assignedTarget} isCarrying={drone.isCarrying}");
        // reset if object lost
        if (drone.assignedTarget == null){
            drone.ClearAssignment();
            return idleState;
        }

        if (drone.isLeadDrone && !drone.isCarrying){
            drone.ClearAssignment();
            return idleState;
        }

        // just drop it if no reattach point
        if (drone.reattachPoint == null){
            return dropOffState;
        }

        // Fly directly to the reattach point (no hover offset — drone descends to deliver)
        Vector3 deliveryPos = drone.reattachPoint.position + Vector3.up * 1f;

        // Escort drones fly slightly offset so they don't stack on the lead
        if (!drone.isLeadDrone){
            float angle = drone.orbitAngleOffset * Mathf.Deg2Rad;
            deliveryPos += new Vector3(Mathf.Cos(angle) * 2f, 0.5f, Mathf.Sin(angle) * 2f);
        }

        bool arrived = drone.MoveToward(deliveryPos);

        if (arrived){
            return dropOffState;
        }

        return this;
    }
}
