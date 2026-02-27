using UnityEngine;
public class TestMover : MonoBehaviour {
    Rigidbody rb;
    void Awake() { rb = GetComponent<Rigidbody>(); }
    void FixedUpdate() {
        rb.MovePosition(transform.position + Vector3.right * 0.1f);
    }
}
