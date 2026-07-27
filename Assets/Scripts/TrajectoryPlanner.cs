using UnityEngine;

/// <summary>
/// Guidance layer: walks the waypoint polyline from SimConfig, alternating between
/// "rotate in place to face the next leg" and "drive straight to the next waypoint".
/// Produces smooth (slew-rate limited) linear/angular velocity references plus small
/// cross-track/heading feedback corrections. Never touches the Transform directly -
/// it only reads the current pose and outputs targets for DifferentialDriveController
/// to track via physics.
/// </summary>
public class TrajectoryPlanner : MonoBehaviour
{
    public Rigidbody body;

    enum Phase { Rotating, Moving, Finished }
    Phase phase;
    int legIndex; // index of the waypoint we are currently heading towards (Moving), or have just reached (Rotating)

    Vector2 legFrom, legTo, legDir;
    float targetHeadingDeg;

    public float VRef { get; private set; }
    public float OmegaRef { get; private set; } // rad/s
    public bool IsFinished => phase == Phase.Finished;

    // Tunables
    const float PositionEpsilon = 0.03f;
    const float HeadingEpsilonDeg = 1.5f;
    const float SpeedSettleEpsilon = 0.07f;
    const float YawSettleEpsilonDeg = 3f;

    const float KpDistance = 8.0f;
    const float KpHeadingHold = 2.0f;
    const float KpCrossTrack = 2.5f;
    const float KpHeadingTurn = 3.0f;

    void Start()
    {
        legIndex = 1; // Waypoints[0] is the spawn point itself
        BeginLegTowards(legIndex);
    }

    void BeginLegTowards(int index)
    {
        legFrom = SimConfig.Waypoints[index - 1];
        legTo = SimConfig.Waypoints[index];
        legDir = (legTo - legFrom).normalized;
        targetHeadingDeg = Mathf.Atan2(legDir.x, legDir.y) * Mathf.Rad2Deg; // world heading matching Unity's forward=+Z convention

        float currentHeading = transform.eulerAngles.y;
        float headingErr = Mathf.Abs(Mathf.DeltaAngle(currentHeading, targetHeadingDeg));
        phase = headingErr > HeadingEpsilonDeg ? Phase.Rotating : Phase.Moving;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        float maxLinAccel = SimConfig.DesignMaxAccel;
        float maxAngAccelRad = SimConfig.MaxAngularAccelDeg * Mathf.Deg2Rad;
        float maxAngSpeedRad = SimConfig.MaxAngularSpeedDeg * Mathf.Deg2Rad;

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

            float desiredOmega = Mathf.Clamp(headingErrRad * KpHeadingTurn, -maxAngSpeedRad, maxAngSpeedRad);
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

            // Kinematic braking curve instead of plain proportional control: this is the
            // speed at which decelerating from here at exactly maxLinAccel reaches zero
            // right at distanceRemaining=0 (v = sqrt(2*a*d)). A proportional (Kp*distance)
            // profile has a long asymptotic tail that let the device overshoot by
            // 0.1-0.3m in testing - enough to clip a wall in these tight 0.6m corridors.
            float brakingSpeed = Mathf.Sqrt(2f * maxLinAccel * Mathf.Max(distanceRemaining, 0f));
            float desiredV = Mathf.Clamp(brakingSpeed, 0f, SimConfig.CruiseSpeed);
            VRef = Mathf.MoveTowards(VRef, desiredV, maxLinAccel * dt);

            // Small guidance feedback: cross-track error (perpendicular to the leg) + heading hold.
            Vector2 perp = new Vector2(-legDir.y, legDir.x);
            float crossTrack = Vector2.Dot(pos2D - legFrom, perp);
            float headingErrDeg = Mathf.DeltaAngle(headingDeg, targetHeadingDeg);

            // NOTE: perp = legDir rotated -90 deg, which is the opposite sense from a
            // positive omega turn (positive omega bends heading toward +X for a
            // heading-0/+Z leg) - so the correction needs a POSITIVE crossTrack
            // coefficient here, not negative, to actually steer back onto the line.
            float desiredOmega = Mathf.Clamp(crossTrack * KpCrossTrack + headingErrDeg * Mathf.Deg2Rad * KpHeadingHold,
                -maxAngSpeedRad, maxAngSpeedRad);
            OmegaRef = Mathf.MoveTowards(OmegaRef, desiredOmega, maxAngAccelRad * dt);

            // Both conditions are required: reaching the waypoint's neighborhood while
            // still carrying speed must NOT trigger the turn early, or residual momentum
            // carries the device past the waypoint (and, near a junction, into a wall)
            // before it starts rotating in place.
            bool positionDone = distanceRemaining < PositionEpsilon;
            bool speedSettled = body.velocity.magnitude < SpeedSettleEpsilon;
            if (positionDone && speedSettled)
            {
                if (legIndex >= SimConfig.Waypoints.Length - 1)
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
