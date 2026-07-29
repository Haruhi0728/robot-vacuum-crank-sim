using UnityEngine;

/// <summary>
/// V2 experiment: tuning overrides only. Course geometry, robot dimensions, mass, COM
/// height, and camera-head height all still come from the original SimConfig (unchanged,
/// still required/verified) - this class only holds the values that differ between V1
/// (direct-force propulsion, conservative speed, zero contact friction) and V2 (same
/// direct-force propulsion, but with the force ceiling additionally derived from an
/// explicit friction coefficient, and faster).
/// </summary>
public static class SimConfigV2
{
    // Real, physically meaningful wheel/floor friction ("摩擦が存在するものとし" per the
    // assignment), used analytically by DifferentialDriveControllerV2 to cap the applied
    // force at (friction coefficient * weight) - see that class's doc comment.
    public const float WheelDynamicFriction = 0.7f;
    public const float WheelStaticFriction = 0.7f;

    // Same actuation plant as V1 (DifferentialDriveControllerV2 mirrors
    // DifferentialDriveController exactly), so V1's proven safety margin between design
    // target and hard clamp applies the same way; pushed up from V1's own 0.75/0.20 for
    // a genuinely faster run now that the earlier WheelCollider-specific instability that
    // motivated keeping V2 conservative no longer exists.
    public const float DesignMaxAccel = 0.85f;
    public const float HardAccelClamp = 0.95f;
    public const float CruiseSpeed = 0.30f;
    public const float MaxAngularSpeedDeg = 150f;
    public const float MaxAngularAccelDeg = 110f;

    // Identical to V1's SimConfig.Waypoints - no reason for V2 to use different margins
    // now that it shares V1's exact actuation technique and overshoot behavior.
    public static readonly Vector2[] Waypoints = new Vector2[]
    {
        new Vector2(0.9f, 0.3f),
        new Vector2(0.4f, 0.3f),
        new Vector2(0.3f, 1.4f),
        new Vector2(1.85f, 1.4f),
        new Vector2(2.1f, 2.6f),
        new Vector2(1.2f, 2.6f),
    };
}
