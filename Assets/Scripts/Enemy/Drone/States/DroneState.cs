using UnityEngine;

/// All drone states inherit from this and override Tick()
public class DroneState : MonoBehaviour{
    public virtual DroneState Tick(DroneController droneController){
        return this;
    }
}
