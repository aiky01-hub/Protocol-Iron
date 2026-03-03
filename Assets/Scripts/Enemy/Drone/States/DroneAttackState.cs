using UnityEngine;

/// Drones attack the player when no limbs need picking up.
/// Each drone gets a unique orbit slot from the DroneManager so they form a ring around the player.
public class DroneAttackState : DroneState{
    [Header("State References")]
    [SerializeField] private DroneMoveToTargetState moveToTargetState;

    [Header("Orbit Settings")]
    [Tooltip("Distance from the player the drones orbit at.")]
    public float orbitRadius = 8f;

    [Tooltip("Height above the player the drones hover at.")]
    public float orbitHeight = 4f;

    [Tooltip("Orbit speed in degrees per second.")]
    public float orbitSpeed = 40f;

    [Header("Shooting Settings")]
    [Tooltip("Delay between shots in seconds.")]
    public float fireRate = 1.5f;

    [Tooltip("Maximum range the drone can shoot from.")]
    public float fireRange = 20f;

    [Tooltip("Damage per shot.")]
    public float damage = 5f;

    [Tooltip("Layers the drone's raycast can hit.")]
    public LayerMask hitLayers;

    [Tooltip("Muzzle flash spawn point. If empty, uses drone transform.")]
    public Transform muzzlePoint;

    private float fireTimer;
    private float currentAngle;

    void Awake(){
        if (moveToTargetState == null)
            moveToTargetState = GetComponent<DroneMoveToTargetState>();
    }

    public override DroneState Tick(DroneController drone){
        // If assigned to pick up a limb, switch to pickup flow
        if (drone.assignedTarget != null){
            return moveToTargetState;
        }

        // Need a player target to attack
        if (drone.attackTarget == null) return this;

        float detectionRange = 15f;
        float distToPlayer = Vector3.Distance(drone.transform.position, drone.attackTarget.position);
        if (distToPlayer <= detectionRange){
            OrbitPlayer(drone);
            FacePlayer(drone);
            ShootAtPlayer(drone);
        }
        return this;
    }

    private void OrbitPlayer(DroneController drone){
        if (drone.attackTarget == null) return;

        Transform player = drone.attackTarget;
        Vector3 playerPos = player.position;

        // Spread drones in a fan in front of the player using their unique orbitAngleOffset.
        // Map the offset (0-360) to a horizontal spread (-spreadAngle to +spreadAngle),
        // and a slight vertical stagger so they don't overlap.
        float spreadAngle = 60f; // total fan width in degrees
        float normalised = (drone.orbitAngleOffset % 360f) / 360f; // 0..1
        float horizontalAngle = Mathf.Lerp(-spreadAngle * 0.5f, spreadAngle * 0.5f, normalised);
        float verticalStagger = Mathf.Sin(normalised * Mathf.PI) * 2f; // gentle arc up/down

        // Rotate the player's forward by the horizontal spread angle
        Quaternion spread = Quaternion.AngleAxis(horizontalAngle, Vector3.up);
        Vector3 spreadDir = spread * player.forward;

        Vector3 targetPos = playerPos
            + spreadDir * orbitRadius
            + Vector3.up * (orbitHeight + verticalStagger);

        drone.MoveToward(targetPos);
    }

    private void FacePlayer(DroneController drone){
        Vector3 dirToPlayer = drone.transform.position - drone.attackTarget.transform.position;
        dirToPlayer.y = 0f;
        if (dirToPlayer.sqrMagnitude > 0.01f){
            Quaternion lookRot = Quaternion.LookRotation(dirToPlayer);
            drone.transform.rotation = Quaternion.Slerp(
                drone.transform.rotation, lookRot, drone.rotationSpeed * Time.fixedDeltaTime
            );
        }
    }

    private void ShootAtPlayer(DroneController drone){
        fireTimer -= Time.fixedDeltaTime;
        if (fireTimer > 0f) return;

        float distToPlayer = Vector3.Distance(drone.transform.position, drone.attackTarget.transform.position);
        if (distToPlayer > fireRange) return;

        fireTimer = fireRate;

        // Play shoot sound
        drone.PlaySound(drone.shootSound);

        // Raycast toward the player
        Transform shootFrom = muzzlePoint != null ? muzzlePoint : drone.transform;
        Vector3 direction = (drone.attackTarget.transform.position - shootFrom.position).normalized;

        RaycastHit hit;
        if (Physics.Raycast(shootFrom.position, direction, out hit, fireRange, hitLayers)){
            Debug.DrawRay(shootFrom.position, direction * hit.distance, Color.red, 0.5f);
            Debug.Log("[DroneAttack] Hit: " + hit.collider.gameObject.name);

            // dmg
            // IDamagable damagable = hit.collider.GetComponent<IDamagable>();
            // if (damagable != null) damagable.TakeDamage(damage);
        }
        else{
            Debug.DrawRay(shootFrom.position, direction * fireRange, Color.yellow, 0.5f);
        }
    }
}
