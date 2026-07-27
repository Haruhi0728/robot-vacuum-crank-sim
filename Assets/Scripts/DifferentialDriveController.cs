using UnityEngine;

/// <summary>
/// Inner-loop controller: tracks the TrajectoryPlanner's v_ref/omega_ref using PID,
/// then solves the two-wheel equations of motion for the individual wheel forces
/// (F_left, F_right) and applies them at the wheel contact points via
/// Rigidbody.AddForceAtPosition. This is the ONLY way the robot moves - no Transform
/// writes anywhere, satisfying the "physics-only actuation" requirement.
///
/// Equations of motion (planar rigid body, forces applied along the forward axis at
/// the two wheel positions, offset +-halfWheelbase from the center):
///   F_total   = F_left + F_right                (net forward force)
///   T_total   = halfWheelbase * (F_left - F_right)  (net yaw torque about the center)
/// Solving:
///   F_left  = (F_total + T_total/halfWheelbase) / 2
///   F_right = (F_total - T_total/halfWheelbase) / 2
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class DifferentialDriveController : MonoBehaviour
{
    public TrajectoryPlanner planner;
    public Transform wheelLeft;
    public Transform wheelRight;

    Rigidbody body;
    PidController vPid;
    PidController omegaPid;

    public float LastForceTotal { get; private set; }
    public float LastTorqueTotal { get; private set; }

    void Awake()
    {
        body = GetComponent<Rigidbody>();

        // Force PID: velocity error -> desired force (N). Clamp so the resulting
        // acceleration can never exceed the hard safety ceiling.
        // Kd is intentionally 0: at a 0.01 s fixed timestep a raw finite-difference
        // derivative amplifies any noise by ~100x, which was making the controller
        // saturate on noise rather than track the (already slew-rate-limited, i.e.
        // already smooth) reference. Plain PI is both simpler and more stable here.
        float maxForce = SimConfig.HardAccelClamp * SimConfig.TotalMass;
        vPid = new PidController(20f, 2f, 0f) { OutputMin = -maxForce, OutputMax = maxForce };

        // Torque PID: yaw-rate error -> desired torque (N*m). No hard rule limits yaw
        // acceleration (see design notes: the camera head sits on the rotation axis),
        // but we still bound it generously for numerical stability.
        float maxTorque = 15f;
        omegaPid = new PidController(3f, 0.2f, 0f) { OutputMin = -maxTorque, OutputMax = maxTorque };
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        float currentV = Vector3.Dot(body.velocity, transform.forward);
        float currentOmega = body.angularVelocity.y;

        float forceTotal = vPid.Step(planner.VRef - currentV, dt);
        float torqueTotal = omegaPid.Step(planner.OmegaRef - currentOmega, dt);

        LastForceTotal = forceTotal;
        LastTorqueTotal = torqueTotal;

        float halfWb = SimConfig.HalfWheelbase;
        float fLeft = (forceTotal + torqueTotal / halfWb) * 0.5f;
        float fRight = (forceTotal - torqueTotal / halfWb) * 0.5f;

        // Apply at the wheels' X offset but at the center-of-mass HEIGHT, not the wheels'
        // true ground-level height. Applying thrust ~0.46 m below the COM (wheel height
        // 0.04 m vs COM 0.5 m) creates a large parasitic pitch torque that tips/rocks this
        // top-heavy device and corrupts the intended planar yaw control. Real wheel height
        // only matters for rolling contact (already simplified away per the assignment's
        // "ignore minor losses" allowance); keeping the drive-force line of action level
        // with the COM keeps the model planar, which is what the accel-limit control
        // strategy assumes.
        Vector3 leftPoint = transform.TransformPoint(new Vector3(-halfWb, SimConfig.CenterOfMassHeight, 0f));
        Vector3 rightPoint = transform.TransformPoint(new Vector3(halfWb, SimConfig.CenterOfMassHeight, 0f));

        body.AddForceAtPosition(transform.forward * fLeft, leftPoint, ForceMode.Force);
        body.AddForceAtPosition(transform.forward * fRight, rightPoint, ForceMode.Force);
    }
}
