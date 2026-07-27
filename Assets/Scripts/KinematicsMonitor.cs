using UnityEngine;

/// <summary>
/// Tracks the exact rigid-body kinematics of the camera head TOP point every FixedUpdate,
/// using the general rigid-body point-acceleration formula:
///   a_point = a_com + alpha x r + omega x (omega x r)
/// where r is the offset from the center of mass to the camera head point.
/// Only the horizontal (X,Z) component is reported, since gravity/vertical motion is
/// explicitly excluded by the assignment ("重力加速度は含めない").
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class KinematicsMonitor : MonoBehaviour
{
    public Transform cameraHeadTop;

    Rigidbody rb;

    Vector3 prevComVelocity;
    Vector3 prevOmega;
    Vector3 prevHorizontalAccel;
    Vector3 filteredAccel;
    bool hasPrev;

    // Single-pole low-pass filter on the raw finite-difference acceleration. PhysX's
    // discrete per-step contact resolution (continuous collision detection, near-zero
    // friction) adds small step-to-step position/velocity jitter that a raw a=dv/dt
    // finite difference amplifies into large spurious spikes (observed: alternating
    // ~0 / ~3.5 m/s^2 between consecutive 0.01s steps while the robot was merely
    // spinning in place at constant angular acceleration). A real accelerometer would
    // have finite bandwidth too, so filtering with a short time constant is both
    // physically reasonable and necessary to read the genuine underlying motion.
    const float FilterTimeConstant = 0.08f; // seconds

    float FilterAlpha(float dt) => dt / (FilterTimeConstant + dt);

    public float CurrentHorizontalAccel { get; private set; }
    public float CurrentJerk { get; private set; }
    public float CurrentSpeed { get; private set; }      // COM horizontal speed
    public float CurrentYawRate { get; private set; }     // rad/s

    public float MaxHorizontalAccel { get; private set; }
    public float MaxJerk { get; private set; }
    public float MaxSpeed { get; private set; }
    public float MaxYawRateAbs { get; private set; }

    double accelSum;
    int accelSamples;
    public float AverageHorizontalAccel => accelSamples > 0 ? (float)(accelSum / accelSamples) : 0f;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    public void ResetStats()
    {
        MaxHorizontalAccel = 0f;
        MaxJerk = 0f;
        MaxSpeed = 0f;
        MaxYawRateAbs = 0f;
        accelSum = 0;
        accelSamples = 0;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        Vector3 comVelocity = rb.velocity;
        Vector3 omega = rb.angularVelocity;
        Vector3 r = cameraHeadTop.position - rb.worldCenterOfMass;

        Vector3 pointVelocity = comVelocity + Vector3.Cross(omega, r);
        CurrentSpeed = new Vector2(comVelocity.x, comVelocity.z).magnitude;
        CurrentYawRate = omega.y;

        if (hasPrev)
        {
            Vector3 aCom = (comVelocity - prevComVelocity) / dt;
            Vector3 alpha = (omega - prevOmega) / dt;
            Vector3 aPoint = aCom + Vector3.Cross(alpha, r) + Vector3.Cross(omega, Vector3.Cross(omega, r));

            Vector3 aHorizontalRaw = new Vector3(aPoint.x, 0f, aPoint.z);
            float k = FilterAlpha(dt);
            filteredAccel = Vector3.Lerp(filteredAccel, aHorizontalRaw, k);
            CurrentHorizontalAccel = filteredAccel.magnitude;

            Vector3 jerkVec = (filteredAccel - prevHorizontalAccel) / dt;
            CurrentJerk = jerkVec.magnitude;

            prevHorizontalAccel = filteredAccel;
        }
        else
        {
            CurrentHorizontalAccel = 0f;
            CurrentJerk = 0f;
            filteredAccel = Vector3.zero;
            prevHorizontalAccel = Vector3.zero;
        }

        prevComVelocity = comVelocity;
        prevOmega = omega;
        hasPrev = true;

        if (RaceTimer.Instance != null && RaceTimer.Instance.IsRunning)
        {
            MaxHorizontalAccel = Mathf.Max(MaxHorizontalAccel, CurrentHorizontalAccel);
            MaxJerk = Mathf.Max(MaxJerk, CurrentJerk);
            MaxSpeed = Mathf.Max(MaxSpeed, CurrentSpeed);
            MaxYawRateAbs = Mathf.Max(MaxYawRateAbs, Mathf.Abs(CurrentYawRate));
            accelSum += CurrentHorizontalAccel;
            accelSamples++;
        }
    }
}
