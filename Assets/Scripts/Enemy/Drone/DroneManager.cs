using System.Collections.Generic;
using UnityEngine;

/// Manages a pool of drones and assigns them to pick up fallen robot limbs.
/// Populate the drones list with  drone GameObjects(objects need to have DroneController component)

public class DroneManager : MonoBehaviour{
    [Header("Drone Pool")]
    [Tooltip("All drones managed by this manager. Populate in the Inspector.")]
    public List<DroneController> drones = new List<DroneController>();

    [Header("Auto-Detection")]
    [Tooltip("If true, the manager scans the scene each frame for CarriableObjects that need pickup.")]
    public bool autoDetectFallenLimbs = true;

    [Tooltip("How often (in seconds) to scan for fallen limbs. Lower = more responsive but more costly.")]
    public float scanInterval = 0.5f;

    [Header("Detection Settings")]
    [Tooltip("Maximum distance from the boss to detect fallen limbs. 0 = unlimited.")]
    public float maxDetectionRange = 50f;

    [Tooltip("Reference to the boss transform, used as center for range checks.")]
    public Transform bossTransform;

    private float scanTimer;

    // Track already assigned objects
    private HashSet<CarriableObject> assignedObjects = new HashSet<CarriableObject>();

    void Start(){
        // Register manager on all drones
        foreach (var drone in drones){
            if (drone != null)
                drone.manager = this;
        }
    }

    void Update(){
        if (!autoDetectFallenLimbs) return;

        scanTimer -= Time.deltaTime;
        if (scanTimer <= 0f){
            scanTimer = scanInterval;
            ScanForFallenLimbs();
        }
    }

    /// Scans for fallen limbs and assigns drones to pick it up
    private void ScanForFallenLimbs(){
        CarriableObject[] allCarriable = FindObjectsByType<CarriableObject>(FindObjectsSortMode.None);

        foreach (var obj in allCarriable){
            if (!obj.needsPickup) continue;
            if (obj.isAssigned) continue;
            if (obj.isBeingCarried) continue;
            if (assignedObjects.Contains(obj)) continue;

            // Range check
            if (maxDetectionRange > 0f && bossTransform != null){
                float dist = Vector3.Distance(obj.transform.position, bossTransform.position);
                if (dist > maxDetectionRange) continue;
            }

            RequestPickup(obj);
        }
    }

    /// Request a drone to pick up a fallen limb
    public bool RequestPickup(CarriableObject target){
        if (target == null) return false;
        if (target.isAssigned || target.isBeingCarried) return false;

        DroneController bestDrone = FindClosestAvailableDrone(target.transform.position);
        if (bestDrone == null){
            Debug.LogWarning("[DroneManager] No available drone to pick up: " + target.gameObject.name);
            return false;
        }

        // Assign drone to fallen limb
        target.isAssigned = true;
        assignedObjects.Add(target);
        bestDrone.AssignPickup(target, target.reattachPoint);

        Debug.Log("[DroneManager] Assigned drone '" + bestDrone.gameObject.name + "' to pick up '" + target.gameObject.name + "'");
        return true;
    }

    public void OnDroneFinishedTask(DroneController drone){
        // Remove the object from set of assigned objects
        if (drone.assignedTarget != null){
            assignedObjects.Remove(drone.assignedTarget);
        }

        Debug.Log("[DroneManager] Drone '" + drone.gameObject.name + "' completed its task.");
    }

    /// Find the closest available drone
    private DroneController FindClosestAvailableDrone(Vector3 position){
        DroneController best = null;
        float bestDist = float.MaxValue;

        foreach (var drone in drones){
            if (drone == null) continue;
            if (!drone.IsAvailable()) continue;

            float dist = Vector3.Distance(drone.transform.position, position);
            if (dist < bestDist){
                bestDist = dist;
                best = drone;
            }
        }

        return best;
    }

    ///  add drone
    public void RegisterDrone(DroneController drone){
        if (!drones.Contains(drone)){
            drones.Add(drone);
            drone.manager = this;
        }
    }

    /// Remove a drone from the pool 
    public void UnregisterDrone(DroneController drone){
        drones.Remove(drone);
    }
}
