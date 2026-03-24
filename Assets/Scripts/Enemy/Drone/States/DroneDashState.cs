using UnityEngine;

/// The drones dash toward the player, then retreat back to attack state.
public class DroneDashState : DroneState{
    [Header("State References")]
    [SerializeField] private DroneAttackState attackState;

    [Header("Dash Settings")]
    [Tooltip("Speed of the dash toward the player.")]
    public float dashSpeed = 30f;

    [Tooltip("How close the drone must get to the player to count as a hit.")]
    public float dashHitDistance = 2f;

    [Tooltip("Damage dealt on a successful dash hit.")]
    public float dashDamage = 10f;

    [Tooltip("How far back the drone retreats after hitting (world units).")]
    public float retreatDistance = 6f;

    [Tooltip("Speed of the retreat movement.")]
    public float retreatSpeed = 10f;

    [Tooltip("Seconds to pause at the retreat point before returning to attack mode.")]
    public float retreatDelay = 0.4f;

    private enum DashPhase { Charging, Retreating, Waiting }
    private DashPhase phase;
    private Vector3 dashTarget;
    private Vector3 retreatTarget;
    private float retreatTimer;
    private bool hasDamaged;

    void Awake(){
        if (attackState == null)
            attackState = GetComponent<DroneAttackState>();
    }

    public void BeginDash(DroneController drone){
        if (drone.attackTarget == null) return;
        dashTarget = drone.attackTarget.position;
        phase = DashPhase.Charging;
        retreatTimer = 0f;
        hasDamaged = false;
    }

    public override DroneState Tick(DroneController drone){
        if (drone.attackTarget == null)
            return attackState;

        if (phase == DashPhase.Charging){
            Vector3 dir = (dashTarget - drone.transform.position);
            float dist = dir.magnitude;

            // Cap velocity so the drone cannot skip past the hit threshold in one frame
            float speed = Mathf.Min(dashSpeed, dist / Time.fixedDeltaTime);

            if (dist <= dashHitDistance){
                // Hit - kill velocity immediately
                if (drone.droneRigidbody != null) drone.droneRigidbody.velocity = Vector3.zero;

                if (!hasDamaged){
                    hasDamaged = true;
                    Debug.Log("[DroneDash] Hit player!");
                    // TODO: drone.attackTarget.GetComponent<IDamagable>()?.TakeDamage(dashDamage);
                }

                retreatTarget = drone.transform.position + (-dir.normalized) * retreatDistance;
                phase = DashPhase.Retreating;
            }
            else{
                if (drone.droneRigidbody != null)
                    drone.droneRigidbody.velocity = dir.normalized * speed;
                else
                    drone.transform.position += dir.normalized * speed * Time.fixedDeltaTime;
            }
        }
        else if (phase == DashPhase.Retreating){
            Vector3 retDir  = (retreatTarget - drone.transform.position);
            float retDist = retDir.magnitude;

            if (retDist > 0.5f){
                float speed = Mathf.Min(retreatSpeed, retDist / Time.fixedDeltaTime);
                if (drone.droneRigidbody != null)
                    drone.droneRigidbody.velocity = retDir.normalized * speed;
                else
                    drone.transform.position += retDir.normalized * speed * Time.fixedDeltaTime;
            }
            else{
                // Arrived at retreat point — pause before attacking again
                if (drone.droneRigidbody != null) drone.droneRigidbody.velocity = Vector3.zero;
                retreatTimer = retreatDelay;
                phase = DashPhase.Waiting;
            }
        }
        else{
            // Waiting phase: count down then back to attack state
            retreatTimer -= Time.fixedDeltaTime;
            if (retreatTimer <= 0f)
                return attackState;
        }

        return this;
    }
}
