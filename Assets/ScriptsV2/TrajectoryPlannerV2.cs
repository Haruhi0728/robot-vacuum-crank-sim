using UnityEngine;

/// <summary>
/// Same guidance logic as V1's TrajectoryPlanner (waypoint polyline, kinematic braking
/// curve, cross-track/heading feedback), just reading its speed/accel tuning from
/// SimConfigV2 (faster) while still using SimConfigV2.Waypoints for the course geometry
/// itself, which is unchanged.
/// </summary>
public class TrajectoryPlannerV2 : MonoBehaviour
{
    public Rigidbody body;

    enum Phase { Rotating, Moving, Finished }
    Phase phase;
    int legIndex;

    Vector2 legFrom, legTo, legDir;
    float targetHeadingDeg;

    public float VRef { get; private set; }
    public float OmegaRef { get; private set; }
    public bool IsFinished => phase == Phase.Finished;
    public bool IsRotating => phase == Phase.Rotating;

    const float PositionEpsilon = 0.03f;
    const float HeadingEpsilonDeg = 1.5f;
    const float SpeedSettleEpsilon = 0.07f;
    const float YawSettleEpsilonDeg = 8f;

    // Tried raising KpCrossTrack to 3.0 assuming the now-robust direct-torque yaw PID
    // could handle a stronger correction; instead it made things worse - a stronger
    // cross-track command drives a stronger chassis yaw torque, and the resulting more
    // aggressive attitude changes were enough to intermittently unweight a wheel (both
    // wheels reporting ungrounded together), and once ungrounded there is zero friction
    // available to brake translational speed at all, reproducing the original runaway.
    // Back to the gentler value.
    const float KpDistance = 8.0f;
    const float KpHeadingHold = 1.2f;
    const float KpCrossTrack = 1.5f;
    const float KpHeadingTurn = 2.0f;
    const float KdHeadingTurn = 0.5f;

    void Start()
    {
        legIndex = 1;
        BeginLegTowards(legIndex);
    }

    void BeginLegTowards(int index)
    {
        legFrom = SimConfigV2.Waypoints[index - 1];
        legTo = SimConfigV2.Waypoints[index];
        legDir = (legTo - legFrom).normalized;
        targetHeadingDeg = Mathf.Atan2(legDir.x, legDir.y) * Mathf.Rad2Deg;

        float currentHeading = transform.eulerAngles.y;
        float headingErr = Mathf.Abs(Mathf.DeltaAngle(currentHeading, targetHeadingDeg));
        phase = headingErr > HeadingEpsilonDeg ? Phase.Rotating : Phase.Moving;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        float maxLinAccel = SimConfigV2.DesignMaxAccel;
        float maxAngAccelRad = SimConfigV2.MaxAngularAccelDeg * Mathf.Deg2Rad;
        float maxAngSpeedRad = SimConfigV2.MaxAngularSpeedDeg * Mathf.Deg2Rad;

        if (phase == Phase.Finished)
        {
            VRef = 0f;
            OmegaRef = 0f;
            return;
        }

        Vector2 pos2D = new Vector2(transform.position.x, transform.position.z);
        float headingDeg = transform.eulerAngles.y;

        if (phase == Phase.Rotating)
        {
            float headingErrDeg = Mathf.DeltaAngle(headingDeg, targetHeadingDeg);
            float headingErrRad = headingErrDeg * Mathf.Deg2Rad;

            // PD instead of pure P: the HingeJoint-motor drive tracks a velocity command
            // almost instantly (far stiffer than V1's force-integrated plant), so a pure
            // proportional heading controller had essentially no damping and settled into
            // a sustained yaw oscillation instead of converging. Subtracting a term
            // proportional to the CURRENT yaw rate actively brakes the turn as it
            // approaches/overshoots the target, which is what actually lets it settle.
            float currentOmega = body.angularVelocity.y;
            float desiredOmega = Mathf.Clamp(headingErrRad * KpHeadingTurn - currentOmega * KdHeadingTurn, -maxAngSpeedRad, maxAngSpeedRad);
            OmegaRef = Mathf.MoveTowards(OmegaRef, desiredOmega, maxAngAccelRad * dt);
            VRef = 0f;

            bool headingDone = Mathf.Abs(headingErrDeg) < HeadingEpsilonDeg;
            bool yawSettled = Mathf.Abs(body.angularVelocity.y) * Mathf.Rad2Deg < YawSettleEpsilonDeg;
            if (headingDone && yawSettled)
            {
                phase = Phase.Moving;
                OmegaRef = 0f;
            }
        }
        else if (phase == Phase.Moving)
        {
            Vector2 toTarget = legTo - pos2D;
            float distanceRemaining = Vector2.Dot(toTarget, legDir);

            float brakingSpeed = Mathf.Sqrt(2f * maxLinAccel * Mathf.Max(distanceRemaining, 0f));
            float desiredV = Mathf.Clamp(brakingSpeed, 0f, SimConfigV2.CruiseSpeed);
            VRef = Mathf.MoveTowards(VRef, desiredV, maxLinAccel * dt);

            Vector2 perp = new Vector2(-legDir.y, legDir.x);
            float crossTrack = Vector2.Dot(pos2D - legFrom, perp);
            float headingErrDeg = Mathf.DeltaAngle(headingDeg, targetHeadingDeg);

            float desiredOmega = Mathf.Clamp(
                crossTrack * KpCrossTrack + headingErrDeg * Mathf.Deg2Rad * KpHeadingHold - body.angularVelocity.y * KdHeadingTurn,
                -maxAngSpeedRad, maxAngSpeedRad);
            OmegaRef = Mathf.MoveTowards(OmegaRef, desiredOmega, maxAngAccelRad * dt);

            bool positionDone = distanceRemaining < PositionEpsilon;
            bool speedSettled = body.velocity.magnitude < SpeedSettleEpsilon;
            if (positionDone && speedSettled)
            {
                if (legIndex >= SimConfigV2.Waypoints.Length - 1)
                {
                    phase = Phase.Finished;
                    VRef = 0f;
                    OmegaRef = 0f;
                }
                else
                {
                    legIndex++;
                    BeginLegTowards(legIndex);
                }
            }
        }
    }
}
