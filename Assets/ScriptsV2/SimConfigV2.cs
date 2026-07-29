using UnityEngine;

/// <summary>
/// V2 experiment: tuning overrides only. Course geometry, robot dimensions, mass, COM
/// height, and camera-head height all still come from the original SimConfig (unchanged,
/// still required/verified) - this class only holds the values that differ between V1
/// (direct-force propulsion, very conservative speed, zero contact friction) and V2
/// (real motor+friction driven wheels, faster).
/// </summary>
public static class SimConfigV2
{
    // Real, physically meaningful wheel/floor friction ("摩擦が存在するものとし" per the
    // assignment) instead of V1's 0/0 workaround. This works now because traction comes
    // from an actual driven, rolling wheel contact instead of a force injected straight
    // into the chassis away from any real contact point.
    public const float WheelDynamicFriction = 0.7f;
    public const float WheelStaticFriction = 0.7f;

    public const float WheelMass = 0.10f; // kg, each of the 2 wheels

    // The one full clean completion so far (116.15s) measured a brief 1.028 m/s^2 spike
    // right at the very start (t=1.35s, 0.13 m/s - clearly a startup transient, not a
    // cruise/turn event). Both a startup settle delay and a lower DesignMaxAccel were
    // tried to fix it and each destabilized the (evidently timing/parameter-sensitive)
    // rest of the run rather than just trimming the spike, so both were reverted - back
    // to the exact values that produced the known-good complete run. The actual root
    // cause (the robot spawning with a real air-gap under the wheels, so it free-falls
    // and bounces onto the suspension right as the motors engage) is fixed at the
    // source in RobotFactoryV2 instead, without touching any control gains.
    public const float DesignMaxAccel = 0.90f;
    public const float HardAccelClamp = 0.98f;
    // Pulled back further: even after fixing pivot turns, the wheel RPM tracking was
    // still letting translational speed overshoot the cruise cap by 2x+ on longer straight
    // legs (momentum building up faster than the P loop's braking authority could arrest),
    // drifting off the intended line before the next corner. Prioritize a clean, complete
    // run first; can push speed back up once that is solid.
    // Lowering this further (tried 0.17) did not reliably help and in fact made a
    // different corner worse - this system is quite sensitive to exact speed near
    // corners (small changes shift WHEN a drift/overshoot lines up with a wall, not
    // whether one happens), so 0.20 (the best and reproducible result so far, reaching
    // leg 4 of 5) is kept and the specific corner clip is addressed via waypoint margin
    // instead of a blanket speed change.
    public const float CruiseSpeed = 0.20f;
    // Pivot turns are now driven by direct chassis torque (same technique/gains as V1),
    // not by WheelCollider RPM tracking, so V1's proven values apply again.
    public const float MaxAngularSpeedDeg = 150f;
    public const float MaxAngularAccelDeg = 110f;

    // Motor torque cap. Raised to 6.0 earlier to escape a bang-bang chatter that turned
    // out to actually be caused by an unstable KpRpm gain (since fixed) - 6.0 N*m is far
    // more than translation actually needs (~9N total thrust at the 0.9 m/s^2 design
    // accel is only ~0.18 N*m/wheel), and that large spare authority was the problem in a
    // different way: on the rare step a wheel loses ground contact (a bump, a transient
    // chassis wobble), the wheel's own rotational inertia is tiny, so a sustained 6 N*m
    // spins it up to 100s of rpm in a fraction of a second while airborne - and once it
    // regains contact at that speed, the resulting slip/kick was enough to knock it back
    // off the ground, sometimes never recovering (chassis left coasting with zero
    // friction, unable to brake or steer). A modest cap acts like simple traction control:
    // still comfortably more than translation needs, but not enough for one ungrounded
    // step to spin a wheel up into a runaway.
    public const float MaxMotorForce = 2.0f; // N*m per wheel

    // Same S-crank course as V1 (SimConfig.Waypoints), but with extra overshoot margin
    // at every rotation stop - the real motor+friction drive at this higher cruise speed
    // overshoots by a larger margin (~0.15-0.2m observed) than V1's direct-force model did.
    // P3 nudged from 1.75 to 1.85 (further from the connector-B corridor's left edge at
    // x=1.8): the run that got furthest (95.7s, into leg 4/5) still clipped ObstacleA's
    // corner right at that connector entrance, with residual cross-track drift from the
    // P3 turn not fully resolved before crossing into the corridor - starting the next
    // leg from further inside the safe column gives that correction more room.
    public static readonly Vector2[] Waypoints = new Vector2[]
    {
        new Vector2(0.9f, 0.3f),
        new Vector2(0.5f, 0.3f),
        new Vector2(0.3f, 1.4f),
        new Vector2(1.85f, 1.4f),
        new Vector2(2.1f, 2.7f),
        new Vector2(1.2f, 2.7f),
    };
}
