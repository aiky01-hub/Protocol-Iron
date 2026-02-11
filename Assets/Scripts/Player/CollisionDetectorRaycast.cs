using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Collision : MonoBehaviour
{
    public LayerMask detectionLayers;
    public bool isColliding { get; private set; }
    public Vector3 rayDirection = Vector3.forward;
    Vector3 finalRayDirection;
    public float rayLength = 1.0f;
    public bool rotateWithTransform = false;

    [HideInInspector] public RaycastHit outHit;

    // Update is called once per frame
    void Update()
    {
        finalRayDirection = rotateWithTransform ? transform.TransformDirection(rayDirection) : rayDirection;

        RaycastHit hit;
        bool hitDetected = Physics.Raycast(
            transform.position,
            finalRayDirection.normalized * rayLength, out hit, rayLength, detectionLayers
        );
        outHit = hit;

        if (hitDetected && !isColliding)
        {
            SetCollisionState(true);
        }
        else
        {
            SetCollisionState(false);
        }
    }

    public void SetCollisionState(bool state)
    {
        if (!isColliding != state)
        {
            isColliding = state;
        }
    }

    private void OawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position, finalRayDirection.normalized * rayLength);
    }
}
