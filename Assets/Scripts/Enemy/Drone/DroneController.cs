using UnityEngine;

/// controller for a drone.
/// Holds references to the drones components and its current assignment.
public class DroneController : MonoBehaviour{
    [Header("State Machine")]
    public DroneState startingState;
    [SerializeField] private DroneState _currentState;

    public DroneState currentState{
        get => _currentState;
        set => _currentState = value;
    }

    [Header("Movement")]
    [Tooltip("Speed when flying toward a target or returning.")]
    public float flySpeed = 8f;

    [Tooltip("How fast the drone rotates toward its destination.")]
    public float rotationSpeed = 5f;

    [Tooltip("Vertical offset above the ground the drone hovers at.")]
    public float hoverHeight = 3f;

    [Tooltip("How close the drone must be to a destination to consider itself arrived.")]
    public float arrivalThreshold = 0.5f;

    [Header("Hover Bob (cosmetic)")]
    [Tooltip("Amplitude of the idle hover bob.")]
    public float hoverBobAmplitude = 0.25f;

    [Tooltip("Speed of the idle hover bob.")]
    public float hoverBobFrequency = 2f;

    [Header("Carry Settings")]
    [Tooltip("Local offset where the carried object is held beneath the drone.")]
    public Vector3 carryOffset = new Vector3(0f, -1f, 0f);

    [Tooltip("How quickly the carried object lerps into the carry position.")]
    public float carryLerpSpeed = 10f;

    [Header("Audio")]
    [Tooltip("Looping hover/hum sound. Plays continuously while the drone is alive.")]
    public AudioClip hoverSound;

    [Tooltip("Sound played when the drone fires a shot.")]
    public AudioClip shootSound;

    [Tooltip("Sound played when the drone picks up a limb.")]
    public AudioClip pickupSound;

    [Tooltip("Sound played when the drone drops off a limb.")]
    public AudioClip dropOffSound;

    // ---- Cached components ----
    [HideInInspector] public AudioSource audioSource;

    // ---- Runtime state ----

    /// The boss limb assigned to the drone.
    [HideInInspector] public CarriableObject assignedTarget;

    [HideInInspector] public Transform reattachPoint;

    [HideInInspector] public bool isCarrying;

    [HideInInspector] public DroneManager manager;

    /// The player the drone should attack when not picking up limbs.
    [HideInInspector] public Transform attackTarget;

    /// Unique angle offset so drones spread around the player.
    [HideInInspector] public float orbitAngleOffset;

    /// Whether this drone is the lead drone in a pickup group.
    [HideInInspector] public bool isLeadDrone;

    // ---- Cached components ----
    [HideInInspector] public Rigidbody droneRigidbody;

    void Awake(){
        // Default to DroneIdleState if no starting state is assigned
        if (startingState == null)
            startingState = GetComponent<DroneIdleState>();

        _currentState = startingState;
        droneRigidbody = GetComponent<Rigidbody>();

        // Set up AudioSource
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.spatialBlend = 1f;
        audioSource.minDistance = 2f;
        audioSource.maxDistance = 30f;
        audioSource.rolloffMode = AudioRolloffMode.Linear;

        // Start the hover loop
        if (hoverSound != null){
            audioSource.clip = hoverSound;
            audioSource.loop = true;
            audioSource.Play();
        }
    }

    void FixedUpdate(){
        HandleStateMachine();
    }
    
    private void HandleStateMachine(){
        if (currentState != null)
        {
            DroneState nextState = currentState.Tick(this);
            if (nextState != null)
            {
                currentState = nextState;
            }
        }
    }

    // ---- helper functions ----

    /// Move the drone toward a world-space position using Rigidbody.MovePosition so physics interactions are respected.
    /// Returns true when within arrivalThreshold.
    public bool MoveToward(Vector3 targetPosition){
        Vector3 direction = (targetPosition - transform.position);
        float distance = direction.magnitude;

        if (distance <= arrivalThreshold)
            return true;

        Vector3 step = direction.normalized * flySpeed * Time.fixedDeltaTime;

        // Don't overshoot
        if (step.magnitude > distance)
            step = direction;

        Debug.Log($"[MoveToward] {gameObject.name} pos={transform.position} target={targetPosition} step={step} rb={(droneRigidbody != null ? "OK" : "NULL")}");

        if (droneRigidbody != null){
            droneRigidbody.MovePosition(transform.position + step);
        }
        else{
            transform.position += step;
        }

        // Face movement direction
        Vector3 lookDir = new Vector3(direction.x, 0f, direction.z);
        if (lookDir.sqrMagnitude > 0.001f){
            Quaternion targetRotation = Quaternion.LookRotation(lookDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.fixedDeltaTime);
        }
        return false;
    }

    /// Attach the assigned limb to this drone.
    /// Disables the object's Rigidbody and parents it.
    public void PickUpObject(){
        if (assignedTarget == null) return;

        assignedTarget.OnPickedUp(this);
        isCarrying = true;
        PlaySound(pickupSound);
    }

    /// Release the limb at the current position.
    /// Reenables the objects Rigidbody and unparents it.
    public void DropObject(){
        if (assignedTarget == null) return;

        assignedTarget.OnDroppedOff(this);
        isCarrying = false;
        PlaySound(dropOffSound);
    }

    /// Play a one-shot sound effect on this drone.
    public void PlaySound(AudioClip clip){
        if (clip != null && audioSource != null){
            audioSource.PlayOneShot(clip);
        }
    }

    /// clear the drone's assignment so it returns to idle.
    public void ClearAssignment(){
        assignedTarget = null;
        reattachPoint = null;
        isCarrying = false;
        isLeadDrone = false;

        if (manager != null)
            manager.RecalculateOrbitOffsets();
    }

    /// Assign this drone to pickup a fallen limb
    public void AssignPickup(CarriableObject target, Transform dropOffPoint){
        assignedTarget = target;
        reattachPoint = dropOffPoint;
    }

    public bool IsAvailable(){
        return assignedTarget == null && !isCarrying;
    }

    public string GetCurrentStateName(){
        return currentState != null ? currentState.GetType().Name : "None";
    }
}
