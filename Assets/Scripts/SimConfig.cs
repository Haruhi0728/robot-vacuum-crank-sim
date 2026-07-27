using UnityEngine;

/// <summary>
/// Central place for every dimension/parameter mandated by the assignment sheet
/// (course envelope, corridor width, robot dimensions, physics limits).
/// Course coordinates use Unity's X (left/right) and Z (forward/back) as the
/// horizontal plane, Y as height. All values are in meters / kg / seconds.
/// </summary>
public static class SimConfig
{
    // ---- Course envelope (from the "S字クランク" map, mm converted to m) ----
    public const float CourseWidth = 2.4f;   // overall width (X)
    public const float CourseHeight = 3.0f;  // overall depth (Z)
    public const float CorridorWidth = 0.6f; // constant corridor width

    public const float WallThickness = 0.1f;
    public const float WallHeight = 1.2f;

    // Row bands (Z ranges) and connector columns (X ranges)
    public const float Row1ZMin = 0f, Row1ZMax = 0.6f;
    public const float ConnAZMin = 0.6f, ConnAZMax = 1.2f;
    public const float Row2ZMin = 1.2f, Row2ZMax = 1.8f;
    public const float ConnBZMin = 1.8f, ConnBZMax = 2.4f;
    public const float Row3ZMin = 2.4f, Row3ZMax = 3.0f;

    public const float ConnAXMin = 0f, ConnAXMax = 0.6f;     // left column
    public const float ConnBXMin = 1.8f, ConnBXMax = 2.4f;   // right column

    public const float StartLineX = 0.6f;
    public const float GoalLineX = 1.8f;

    // ---- Robot physical dimensions (required by the assignment) ----
    public const float RobotDiameter = 0.30f;
    public const float RobotRadius = RobotDiameter * 0.5f;
    public const float CameraHeadHeight = 1.00f; // from floor
    public const float TotalMass = 10f;          // kg
    public const float CenterOfMassHeight = 0.50f; // from floor

    public const float WheelRadius = 0.04f;
    public const float HalfWheelbase = 0.12f; // distance from center to each wheel

    // ---- Control / physics limits ----
    public const float MaxHorizontalAccel = 1.00f;      // hard rule (m/s^2)
    public const float DesignMaxAccel = 0.75f;          // planner target, safety margin
    public const float HardAccelClamp = 0.95f;          // absolute safety clamp on applied force

    public const float CruiseSpeed = 0.20f;             // m/s, straight-line cruise speed (kept low for margin in the 0.6m-wide corridors)
    public const float MaxAngularSpeedDeg = 150f;       // deg/s, in-place turn cruise
    public const float MaxAngularAccelDeg = 110f;       // deg/s^2

    public const float FixedTimestep = 0.01f; // 100 Hz, explicit & constant per requirement

    // Waypoints the robot center must pass through, in order (world X,Z).
    // Straight legs alternate with 90 degree in-place turns computed automatically
    // from the heading change between consecutive legs.
    public static readonly Vector2[] Waypoints = new Vector2[]
    {
        // Every waypoint where the device stops and rotates in place is offset from the
        // corridor centerline to leave braking-overshoot margin in the direction of
        // travel (~0.1-0.25m observed) while still keeping >= ~0.2m clearance from the
        // NEAREST wall in the cross-axis too - each row/connector band is only 0.6m tall,
        // so both sides matter: e.g. row2 spans Z=[1.2,1.8], so Z=1.4 leaves 0.2m to the
        // near wall (Z=1.2, ObstacleA) and 0.4m to the far one (Z=1.8, ObstacleB) for
        // overshoot room while approaching from below.
        new Vector2(0.9f, 0.3f),   // P0 spawn point (row1, right of start line)
        // Same reasoning as P3/P4 below: P1 (rotation point, approached in -X) wants
        // margin from the outer left wall (X=0), while the P1->P2 leg through connector
        // A's own X=[0,0.6] band wants to be centered there instead.
        new Vector2(0.4f, 0.3f),   // P1 aligned with connector A column, rotation point
        new Vector2(0.3f, 1.4f),   // P2 through connector A (centered in the 0-0.6 band), into row2
        // P3 and P4 deliberately do NOT share the same X: P3 needs margin from the OUTER
        // wall (X=2.4) for the P2->P3 rotation stop, while the P3->P4 leg needs to be
        // centered in connector B's own X=[1.8,2.4] band for safe passage (connector B is
        // only 0.6m wide - X=1.9 for that whole leg left only 0.1m clearance from its
        // near wall at X=1.8 and caused a collision). The resulting ~2 degree diagonal
        // between them is negligible.
        new Vector2(1.85f, 1.4f),  // P3 across row2, rotation point (extra margin from X=2.4)
        new Vector2(2.1f, 2.6f),   // P4 through connector B, into row3
        new Vector2(1.2f, 2.6f),   // P5 past the goal line, final stop
    };

    public static readonly Quaternion SpawnRotation = Quaternion.Euler(0f, -90f, 0f); // facing -X
}
