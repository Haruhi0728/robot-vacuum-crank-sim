using UnityEngine;

/// <summary>
/// Models the ground-reaction force the device's own base disc would provide once it
/// starts to pitch/roll and its edge touches the floor - the real, physical safety net
/// against tip-over for a device with only 2 side-by-side wheels (no front/back
/// wheelbase). In practice, relying on Unity's discrete collision detection for a fast-
/// spinning convex MeshCollider to catch that contact in time proved unreliable (observed
/// tunneling through the floor at high angular velocity), so this applies the equivalent
/// restoring torque directly and robustly via physics (AddTorque - never touches
/// Transform), active only once tilt exceeds a small dead zone so it does not fight
/// normal driving at all.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class TipStabilizerV2 : MonoBehaviour
{
    Rigidbody rb;

    const float DeadZoneDeg = 2f;
    const float Kp = 60f;   // N*m per rad of tilt beyond the dead zone
    const float Kd = 15f;   // N*m per rad/s of tilt-axis angular velocity

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void FixedUpdate()
    {
        Vector3 up = transform.up;
        float tiltDeg = Vector3.Angle(up, Vector3.up);
        if (tiltDeg <= DeadZoneDeg) return;

        // Axis to rotate "up" back towards world-up around.
        Vector3 axis = Vector3.Cross(up, Vector3.up);
        if (axis.sqrMagnitude < 1e-6f) return;
        axis.Normalize();

        float tiltRad = (tiltDeg - DeadZoneDeg) * Mathf.Deg2Rad;
        // Only damp the tilt-axis component of angular velocity, not the (intentional) yaw.
        float tiltRate = Vector3.Dot(rb.angularVelocity, axis);

        float torqueMag = Kp * tiltRad - Kd * tiltRate;
        rb.AddTorque(axis * torqueMag, ForceMode.Force);
    }
}
