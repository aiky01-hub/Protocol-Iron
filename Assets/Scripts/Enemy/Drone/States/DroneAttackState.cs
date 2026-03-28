using UnityEngine;

/// Drones attack the player when no limbs need picking up.
/// Each drone gets a unique orbit slot from the DroneManager so they form a ring around the player.
public class DroneAttackState : DroneState{
    [Header("State References")]
    [SerializeField] private DroneMoveToTargetState moveToTargetState;
    [SerializeField] private DroneDashState dashState;
    [SerializeField] private DroneIdleState idleState;

    [Header("Detection")]
    [Tooltip("Player must be within this distance for drones to follow and attack.")]
    public float detectionRange = 15f;

    [Header("Formation Settings")]
    [Tooltip("How far in front of the player the drones position themselves.")]
    public float forwardDistance = 6.5f;

    [Tooltip("Left/right spread of the formation.")]
    public float spreadWidth = 5f;

    [Tooltip("Up/down spread of the formation.")]
    public float spreadHeight = 3f;

    [Tooltip("Forward/back depth variation within the formation.")]
    public float spreadDepth = 3f;

    [Tooltip("Base hover height above the player.")]
    public float baseHeight = 5f;

    [Tooltip("Minimum world-space Y the drone is ever placed at (prevents ground clipping).")]
    public float minWorldHeight = 3f;

    [Header("Formation Responsiveness")]
    [Tooltip("How often the formation anchor re-samples player position/forward. Higher = easier to track and shoot drones.")]
    public float anchorResampleInterval = 0.35f;

    [Tooltip("How quickly drones blend toward the sampled anchor. Lower = less sticky to player camera movement.")]
    public float anchorLerpSpeed = 5f;

    [Tooltip("Minimum player movement needed before the formation updates its anchor position.")]
    public float minAnchorMoveDistance = 0.75f;

    [Tooltip("Minimum player turn angle (degrees) needed before the formation updates its facing anchor.")]
    public float minAnchorTurnAngle = 20f;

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

    [Header("Dash Settings")]
    [Tooltip("How often (s) the drone performs a dash attack.")]
    public float dashInterval = 5f;

    private float fireTimer;
    private float dashTimer = -1f; // -1 = uninitialised, set on first tick using drone seed
    private float anchorSampleTimer;
    private bool anchorInitialized;
    private Vector3 desiredAnchorPos;
    private Vector3 desiredAnchorForward;
    private Vector3 anchorPos;
    private Vector3 anchorForward;
    private Vector3 anchorRight;

    void Awake(){
        if (moveToTargetState == null)
            moveToTargetState = GetComponent<DroneMoveToTargetState>();
        if (dashState == null)
            dashState = GetComponent<DroneDashState>();
        if (idleState == null)
            idleState = GetComponent<DroneIdleState>();
    }

    public override DroneState Tick(DroneController drone){
        // If assigned to pick up a limb, switch to pickup flow
        if (drone.assignedTarget != null){
            return moveToTargetState;
        }

        // Need a player target to attack
        if (drone.attackTarget == null) return this;

        float distToPlayer = Vector3.Distance(drone.transform.position, drone.attackTarget.position);
        if (distToPlayer > detectionRange){
            return idleState != null ? idleState : this;
        }

        // Stagger initial dash timer per-drone so they don't all dash simultaneously
        if (dashTimer < 0f)
            dashTimer = (drone.orbitAngleOffset / 360f) * dashInterval;

        UpdateFormationAnchor(drone);

        // Once activated (attack state), always pursue player
        PositionInFrontOfPlayer(drone);
        FacePlayer(drone);

        // Dash atrack
        ShootAtPlayer(drone);

        if (dashState != null){
            dashTimer -= Time.fixedDeltaTime;
            if (dashTimer <= 0f){
                dashTimer = dashInterval;
                dashState.BeginDash(drone);
                return dashState;
            }
        }
        return this;
    }

    private void UpdateFormationAnchor(DroneController drone){
        Transform target = drone.attackTarget;
        if (target == null) return;

        if (!anchorInitialized){
            Vector3 flatForwardInit = new Vector3(target.forward.x, 0f, target.forward.z);
            if (flatForwardInit.sqrMagnitude < 0.001f)
                flatForwardInit = drone.transform.forward;

            desiredAnchorPos = target.position;
            desiredAnchorForward = flatForwardInit.normalized;

            anchorPos = desiredAnchorPos;
            anchorForward = desiredAnchorForward;
            anchorRight = Vector3.Cross(Vector3.up, anchorForward).normalized;

            anchorSampleTimer = anchorResampleInterval;
            anchorInitialized = true;
            return;
        }

        anchorSampleTimer -= Time.fixedDeltaTime;
        if (anchorSampleTimer <= 0f){
            anchorSampleTimer = anchorResampleInterval;

            if (Vector3.Distance(target.position, desiredAnchorPos) >= minAnchorMoveDistance)
                desiredAnchorPos = target.position;

            Vector3 flatForward = new Vector3(target.forward.x, 0f, target.forward.z);
            if (flatForward.sqrMagnitude < 0.001f)
                flatForward = anchorForward;

            Vector3 candidateForward = flatForward.normalized;
            if (Vector3.Angle(desiredAnchorForward, candidateForward) >= minAnchorTurnAngle)
                desiredAnchorForward = candidateForward;
        }

        float t = 1f - Mathf.Exp(-anchorLerpSpeed * Time.fixedDeltaTime);
        anchorPos = Vector3.Lerp(anchorPos, desiredAnchorPos, t);
        anchorForward = Vector3.Slerp(anchorForward, desiredAnchorForward, t).normalized;
        anchorRight = Vector3.Cross(Vector3.up, anchorForward).normalized;
    }

    private void PositionInFrontOfPlayer(DroneController drone){
        if (drone.attackTarget == null) return;

        // Use orbitAngleOffset as a stable per-drone seed so positions
        // are fixed each frame but unique per drone.
        float seed = drone.orbitAngleOffset;

        float offsetX = Mathf.Sin(seed * 0.7f)  * spreadWidth;   // left / right
        float offsetY = Mathf.Sin(seed * 1.3f)  * spreadHeight;  // up / down
        float offsetZ = Mathf.Cos(seed * 0.5f)  * spreadDepth;   // depth variation

        // Build position from cached/smoothed anchor so drones are trackable targets
        Vector3 targetPos = anchorPos
            + anchorForward * (forwardDistance + offsetZ)
            + anchorRight   * offsetX
            + Vector3.up * (baseHeight + offsetY);

        // Ensure drones never go below the minimum world height
        targetPos.y = Mathf.Max(targetPos.y, minWorldHeight);

        // skipRotation=true so FacePlayer controls facing
        drone.MoveToward(targetPos, skipRotation: true);
    }

    private void FacePlayer(DroneController drone){
        Vector3 dirToPlayer = drone.attackTarget.transform.position - drone.transform.position;
        dirToPlayer.y = 0f;
        if (dirToPlayer.sqrMagnitude > 0.01f){
            drone.transform.rotation = Quaternion.LookRotation(-dirToPlayer);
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
