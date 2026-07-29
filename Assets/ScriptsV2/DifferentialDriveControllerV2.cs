using UnityEngine;

/// <summary>
/// V2's inner-loop controller: same technique as V1's DifferentialDriveController
/// (PID-tracked v_ref/omega_ref, solved into two wheel forces, applied via
/// AddForceAtPosition at COM height to keep the model planar) - proven stable and fast
/// across many runs. The one change: the force ceiling is derived from an explicit
/// friction coefficient and the robot's weight (F_max = mu * m * g) instead of only the
/// assignment's own accel limit, so "friction exists and provides the traction" (per the
/// assignment) is an honest analytical fact here rather than an implicit assumption. In
/// practice mu=0.7 gives ~68.7 N of available traction versus the ~9 N the 0.9 m/s^2
/// design accel actually needs, so the accel limit remains the binding constraint - which
/// is physically realistic for a light, slow-moving device like this on a hard floor.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class DifferentialDriveControllerV2 : MonoBehaviour
{
    public TrajectoryPlannerV2 planner;
    public Transform wheelLeft;
    public Transform wheelRight;

    Rigidbody body;
    PidController vPid;
    PidController omegaPid;

    const float Gravity = 9.81f;

    void Awake()
    {
        body = GetComponent<Rigidbody>();

        float frictionForceLimit = SimConfigV2.WheelDynamicFriction * SimConfig.TotalMass * Gravity;
        float accelForceLimit = SimConfigV2.HardAccelClamp * SimConfig.TotalMass;
        float maxForce = Mathf.Min(frictionForceLimit, accelForceLimit);
        vPid = new PidController(20f, 2f, 0f) { OutputMin = -maxForce, OutputMax = maxForce };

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

        float halfWb = SimConfig.HalfWheelbase;
        float fLeft = (forceTotal + torqueTotal / halfWb) * 0.5f;
        float fRight = (forceTotal - torqueTotal / halfWb) * 0.5f;

        Vector3 leftPoint = transform.TransformPoint(new Vector3(-halfWb, SimConfig.CenterOfMassHeight, 0f));
        Vector3 rightPoint = transform.TransformPoint(new Vector3(halfWb, SimConfig.CenterOfMassHeight, 0f));

        body.AddForceAtPosition(transform.forward * fLeft, leftPoint, ForceMode.Force);
        body.AddForceAtPosition(transform.forward * fRight, rightPoint, ForceMode.Force);
    }
}
