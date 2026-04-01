using System.Collections.Generic;
using UnityEngine;

/// Manages a pool of drones.

public class DroneManager : MonoBehaviour{
    [Header("Drone Pool")]
    [Tooltip("All drones managed by this manager. Populate in the Inspector.")]
    public List<DroneController> drones = new List<DroneController>();

    [Header("Player Target")]
    [Tooltip("The player transform. Drones will surround and shoot this target when idle.")]
    public Transform playerTarget;

    [Tooltip("Reference to the boss transform, used as center for range checks.")]
    public Transform bossTransform;

    [Header("Role Group Sizes")]
    [Tooltip("Number of drones that attack the player.")]
    public int attackerGroupSize = 5;

    [Tooltip("Number of drones that hover around boss and handle pickups.")]
    public int bossGuardGroupSize = 5;

    private bool emergencyBossGuardAggroActivated;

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
