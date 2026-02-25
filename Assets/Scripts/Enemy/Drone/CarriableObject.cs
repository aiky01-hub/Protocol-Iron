using UnityEngine;
using UnityEngine.Events;

/// Attached to boss' limbs so the drones can pick them up

[RequireComponent(typeof(Rigidbody))]
public class CarriableObject : MonoBehaviour{
    [Header("Status")]
    [Tooltip("Set to true when this object has detached and needs a drone to retrieve it.")]
    public bool needsPickup = false;

    [Tooltip("True while a drone is currently carrying this object.")]
    [HideInInspector] public bool isBeingCarried = false;

    [Tooltip("True when a drone has been assigned but hasn't picked it up yet.")]
    [HideInInspector] public bool isAssigned = false;

    [Header("Reattach Info")]
    [Tooltip("The Transform on the boss body where this limb should be reattached. " +
             "Set this when the limb detaches so the drone knows where to deliver it.")]
    public Transform reattachPoint;

    [Header("Events")]
    [Tooltip("Fired when a drone picks this object up. " +
             "Use to trigger VFX, disable colliders on the limb, etc.")]
    public UnityEvent onPickedUp;

    [Tooltip("Fired when a drone drops this object off at the reattach point. " +
             "Use to trigger reattach logic, re-parent to boss, play VFX, etc.")]
    public UnityEvent onDroppedOff;
    private Rigidbody rb;
    private Collider[] colliders;

    void Awake(){
        rb = GetComponent<Rigidbody>();
        colliders = GetComponents<Collider>();
    }

    /// Called by DroneController when the drone grabs this object, disables the physics so the object can be carried
    public void OnPickedUp(DroneController drone){
        isBeingCarried = true;
        needsPickup = false;

        // Disable physics set
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;

        // Disable colliders so the limb doesnt collide with things
        SetCollidersEnabled(false);

        // Parent to the drone so it follows
        transform.SetParent(drone.transform);
        transform.localPosition = drone.carryOffset;
        transform.localRotation = Quaternion.identity;

        onPickedUp?.Invoke();
    }

    /// Called by DroneController when the drone reattaches the limb
    public void OnDroppedOff(DroneController drone){
        isBeingCarried = false;
        isAssigned = false;

        //enable colliders
        SetCollidersEnabled(true);

        // Keep kinematic so the limb stays on the boss
        rb.isKinematic = true;

        onDroppedOff?.Invoke();
    }

    /// Signal that a limb has fallen off and needs to be picked up.
    public void MarkForPickup(){
        needsPickup = true;
        isAssigned = false;
        isBeingCarried = false;

        // Make sure limbs fall normally with physics
        rb.isKinematic = false;
    }

    /// Provides the point the limb should be returned to.
    public void MarkForPickup(Transform returnPoint){
        reattachPoint = returnPoint;
        MarkForPickup();
    }

    private void SetCollidersEnabled(bool state){
        colliders = GetComponents<Collider>();
        for (int i = 0; i < colliders.Length; i++){
            if (colliders[i] != null)
                colliders[i].enabled = state;
        }
    }
}
