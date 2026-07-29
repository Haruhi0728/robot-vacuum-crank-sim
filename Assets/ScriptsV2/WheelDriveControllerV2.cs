using UnityEngine;

/// <summary>
/// Hybrid V2 actuation, with yaw and translation fully separated. ALL rotation (both the
/// in-place pivot turns at corners and the small heading/cross-track correction while
/// driving a straight leg) is actuated by direct torque on the chassis Rigidbody, the
/// same technique V1 uses. Translation alone drives through the two WheelColliders
/// (symmetric target RPM, no differential offset baked in for steering), so forward/back
/// motion genuinely rides on real rolling friction.
///
/// An earlier version baked the omega correction into a left/right RPM differential (as a
/// real differential-drive robot would) for both cases. That worked fine for gentle
/// corrections but any real turn - including the small heading-hold nudges during a
/// straight leg - needs near-perfectly-antisymmetric wheel speeds to track cleanly; real
/// imperfections in the per-wheel RPM tracking (slip-curve nonlinearity, torque
/// saturation, tiny left/right asymmetry) meant the achieved yaw rate never quite matched
/// the commanded one, so the heading controller's error never shrank and kept ramping
/// OmegaRef towards its cap - producing the wide skidding arcs and runaway corrections
/// seen in testing. Direct chassis torque sidesteps all of that; wheels are left
/// unpowered (motorTorque=0) whenever there is no translational target so they simply go
/// along for the ride rather than fighting the rotation.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class WheelDriveControllerV2 : MonoBehaviour
{
    public TrajectoryPlannerV2 planner;
    public WheelCollider wheelLeft;
    public WheelCollider wheelRight;

    Rigidbody body;
    PidController omegaPid;

    const float RadPerSecToRpm = 60f / (2f * Mathf.PI);
    // The wheel's own rotational inertia is tiny (I = 0.5*m*r^2 ~= 0.0008 kg*m^2 at
    // wc.mass=1.0, radius=0.04), so this discrete-time P loop's effective per-step gain is
    // KpRpm*dt/I. At dt=0.01 the old KpRpm=0.35 gave a gain of ~4.4 - forward-Euler
    // integration of a first-order feedback loop only converges for gain < 2, so that was
    // numerically UNSTABLE: rpm diverged/oscillated wildly every single step regardless of
    // the true target, which is what was keeping motorTorque pinned at the clamp
    // continuously (in either sign, essentially at random) and is the root cause behind
    // the yaw chatter, grounded flicker, and "never brakes" symptoms seen throughout
    // testing. Comfortably under the stability threshold instead.
    const float KpRpm = 0.03f; // N*m per rpm of error

    public float LastTargetRpmLeft { get; private set; }
    public float LastErrorLeft { get; private set; }

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        // Same gains as V1's DifferentialDriveController.omegaPid - same chassis mass,
        // COM height, and yaw-axis actuation technique, so the same tuning applies.
        omegaPid = new PidController(3f, 0.2f, 0f) { OutputMin = -15f, OutputMax = 15f };
    }

    void FixedUpdate()
    {
        float currentOmega = body.angularVelocity.y;
        float torque = omegaPid.Step(planner.OmegaRef - currentOmega, Time.fixedDeltaTime);
        body.AddTorque(Vector3.up * torque, ForceMode.Force);

        if (planner.IsRotating)
        {
            wheelLeft.motorTorque = 0f;
            wheelRight.motorTorque = 0f;
            return;
        }

        float targetRpm = (planner.VRef / SimConfig.WheelRadius) * RadPerSecToRpm;
        LastTargetRpmLeft = targetRpm;
        LastErrorLeft = targetRpm - wheelLeft.rpm;

        Drive(wheelLeft, targetRpm);
        Drive(wheelRight, targetRpm);
    }

    static void Drive(WheelCollider wc, float targetRpm)
    {
        float error = targetRpm - wc.rpm;
        wc.motorTorque = Mathf.Clamp(error * KpRpm, -SimConfigV2.MaxMotorForce, SimConfigV2.MaxMotorForce);
    }
}
