using System.Collections.Generic;
using UnityEngine;

/// Manages a pool of drones. Drones attack the player by default.
/// When a limb falls off, a group of drones breaks away to retrieve it, then rejoins the attack.

public class DroneManager : MonoBehaviour{
    [Header("Drone Pool")]
    [Tooltip("All drones managed by this manager. Populate in the Inspector.")]
    public List<DroneController> drones = new List<DroneController>();

    [Header("Player Target")]
    [Tooltip("The player transform. Drones will surround and shoot this target when idle.")]
    public Transform playerTarget;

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

    [Header("Group Pickup Settings")]
    [Tooltip("How many drones to send per fallen limb.")]
    public int dronesPerLimb = 4;

    [Header("Role Group Sizes")]
    [Tooltip("Number of drones that attack the player.")]
    public int attackerGroupSize = 5;

    [Tooltip("Number of drones that hover around boss and handle pickups.")]
    public int bossGuardGroupSize = 5;

    private float scanTimer;
    private bool emergencyBossGuardAggroActivated;

    // Track already assigned objects
    private HashSet<CarriableObject> assignedObjects = new HashSet<CarriableObject>();

    void Start(){
        // Auto-find child drones if the list is empty
        if (drones.Count == 0){
            DroneController[] childDrones = GetComponentsInChildren<DroneController>();
            foreach (var d in childDrones){
                drones.Add(d);
            }
            Debug.Log("[DroneManager] Auto-found " + drones.Count + " drones as children.");
        }

        // Auto-find the player if not assigned in Inspector
        if (playerTarget == null){
            FirstPersonController player = FindObjectOfType<FirstPersonController>();
            if (player != null){
                playerTarget = player.transform;
                Debug.Log("[DroneManager] Auto-found player: " + player.gameObject.name);
            }
            else{
                Debug.LogWarning("[DroneManager] No player found in scene!");
            }
        }

        // Register manager and assign initial roles
        for (int i = 0; i < drones.Count; i++){
            if (drones[i] != null){
                drones[i].manager = this;

                if (i < attackerGroupSize)
                    drones[i].role = DroneRole.Attacker;
                else if (i < attackerGroupSize + bossGuardGroupSize)
                    drones[i].role = DroneRole.BossGuard;
                else
                    drones[i].role = DroneRole.Standby;

                ConfigureDroneForRole(drones[i]);
            }
        }

        RecalculateOrbitOffsets();

        // Make drones pass through the boss body so they never collide with it
        if (bossTransform != null){
            Collider[] bossColliders = bossTransform.GetComponentsInChildren<Collider>();
            foreach (DroneController drone in drones){
                if (drone == null) continue;
                Collider[] droneColliders = drone.GetComponentsInChildren<Collider>();
                foreach (Collider dc in droneColliders){
                    foreach (Collider bc in bossColliders){
                        Physics.IgnoreCollision(dc, bc, true);
                    }
                }
            }
        }
    }

    void Update(){
        TryActivateEmergencyBossGuardAggro();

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

    /// Request a group of drones to pick up a fallen limb
    public bool RequestPickup(CarriableObject target){
        if (target == null) return false;
        if (target.isAssigned || target.isBeingCarried) return false;

        // Find multiple available BOSS-GUARD drones sorted by distance
        List<DroneController> availableDrones = FindClosestAvailableDrones(target.transform.position, dronesPerLimb);
        if (availableDrones.Count == 0){
            Debug.LogWarning("[DroneManager] No available drones to pick up: " + target.gameObject.name);
            return false;
        }

        // Assign all drones in the group to the same limb
        // Only the first drone actually carries it; the rest escort
        target.isAssigned = true;
        assignedObjects.Add(target);

        for (int i = 0; i < availableDrones.Count; i++){
            availableDrones[i].AssignPickup(target, target.reattachPoint);
            availableDrones[i].isLeadDrone = (i == 0);
            Debug.Log("[DroneManager] Assigned drone '" + availableDrones[i].gameObject.name
                      + "' to pick up '" + target.gameObject.name + "'"
                      + (i == 0 ? " (LEAD)" : " (ESCORT)"));
        }

        return true;
    }

    public void OnDroneFinishedTask(DroneController drone){
        // Only the lead drone removes the object from tracking
        if (drone.assignedTarget != null && drone.isLeadDrone){
            assignedObjects.Remove(drone.assignedTarget);
        }

        Debug.Log("[DroneManager] Drone '" + drone.gameObject.name + "' completed its task.");
        RecalculateOrbitOffsets();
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

    /// Find N closest available drones
    private List<DroneController> FindClosestAvailableDrones(Vector3 position, int count){
        List<DroneController> available = new List<DroneController>();

        foreach (var drone in drones){
            if (drone == null) continue;
            if (!drone.IsAvailable()) continue;
            if (drone.role != DroneRole.BossGuard) continue;
            available.Add(drone);
        }

        // Sort by distance
        available.Sort((a, b) =>
            Vector3.Distance(a.transform.position, position)
            .CompareTo(Vector3.Distance(b.transform.position, position)));

        // Return up to 'count' drones
        int take = Mathf.Min(count, available.Count);
        return available.GetRange(0, take);
    }

    /// Recalculate orbit offsets for drones currently in attack mode
    public void RecalculateOrbitOffsets(){
        List<DroneController> attackingDrones = new List<DroneController>();
        foreach (var drone in drones){
            if (drone == null) continue;
            if (drone.role == DroneRole.Attacker){
                attackingDrones.Add(drone);
            }
        }

        for (int i = 0; i < attackingDrones.Count; i++){
            attackingDrones[i].orbitAngleOffset = (360f / attackingDrones.Count) * i;
        }
    }

    ///  add drone
    public void RegisterDrone(DroneController drone){
        if (!drones.Contains(drone)){
            drones.Add(drone);
            drone.manager = this;
            drone.role = DroneRole.Standby;
            ConfigureDroneForRole(drone);

            if (bossTransform != null){
                Collider[] bossColliders = bossTransform.GetComponentsInChildren<Collider>();
                Collider[] droneColliders = drone.GetComponentsInChildren<Collider>();
                foreach (Collider dc in droneColliders){
                    foreach (Collider bc in bossColliders){
                        Physics.IgnoreCollision(dc, bc, true);
                    }
                }
            }
        }
    }

    /// Remove a drone from the pool 
    public void UnregisterDrone(DroneController drone){
        drones.Remove(drone);
    }

    /// Called by DroneStatManager when a drone dies
    public void OnDroneDestroyed(DroneController drone){
        if (drone == null) return;

        DroneRole deadRole = drone.role;

        // If drone was handling/assigned a limb, release for reassignment.
        if (drone.assignedTarget != null){
            CarriableObject target = drone.assignedTarget;
            target.isAssigned = false;
            target.isBeingCarried = false;
            assignedObjects.Remove(target);
        }

        assignedObjects.RemoveWhere(obj => obj == null);
        drones.Remove(drone);

        // Promote one standby drone into the dead drone's group.
        if (deadRole == DroneRole.Attacker || deadRole == DroneRole.BossGuard){
            DroneController replacement = GetFirstStandbyDrone();
            if (replacement != null){
                replacement.role = deadRole;
                ConfigureDroneForRole(replacement);
            }
        }

        RecalculateOrbitOffsets();
    }

private DroneController GetFirstStandbyDrone(){
        foreach (var drone in drones){
            if (drone == null) continue;
            if (drone.role != DroneRole.Standby) continue;
            if (!drone.IsAvailable()) continue;
            return drone;
        }
        return null;
    }

    private void ConfigureDroneForRole(DroneController drone){
        if (drone == null) return;

        DroneIdleState idle = drone.GetComponent<DroneIdleState>();

        if (drone.role == DroneRole.Attacker){
            drone.attackTarget = playerTarget;
            if (idle != null) idle.patrolCenter = null;
        }
        else if (drone.role == DroneRole.BossGuard){
            drone.attackTarget = null;
            if (idle != null) idle.patrolCenter = bossTransform;
        }
        else{
            drone.attackTarget = null;
            if (idle != null) idle.patrolCenter = null;
        }
    }

    /// If all non-bossguard drones are dead or the boss is dead, convert all surviving bossguards into attackers.
    private void TryActivateEmergencyBossGuardAggro(){
        if (emergencyBossGuardAggroActivated) return;

        int attackerCount = 0;
        int standbyCount = 0;
        int bossGuardCount = 0;

        foreach (var drone in drones){
            if (drone == null) continue;

            if (drone.role == DroneRole.Attacker) attackerCount++;
            else if (drone.role == DroneRole.Standby) standbyCount++;
            else if (drone.role == DroneRole.BossGuard) bossGuardCount++;
        }

        bool bossDead = IsBossDead();

        // boss dead, or all non-bossguard drones are dead.
        if (bossGuardCount > 0 && (bossDead || (attackerCount == 0 && standbyCount == 0))){
            emergencyBossGuardAggroActivated = true;

            foreach (var drone in drones){
                if (drone == null) continue;
                if (drone.role != DroneRole.BossGuard) continue;

                drone.role = DroneRole.Attacker;
                ConfigureDroneForRole(drone);
            }

            RecalculateOrbitOffsets();
        }
    }

    private bool IsBossDead(){
        if (bossTransform == null) return true;

        BossController boss = bossTransform.GetComponentInParent<BossController>();
        if (boss == null)
            boss = bossTransform.GetComponentInChildren<BossController>();

        if (boss == null) return false;
        return boss.isDead;
    }
}
