using UnityEngine;

// Temporary diagnostic-only component for V2 debugging.
public class DiagLoggerV2 : MonoBehaviour
{
    public Rigidbody chassis;
    public TrajectoryPlannerV2 planner;

    float nextLog;

    void Update()
    {
        if (Time.time < nextLog) return;
        nextLog = Time.time + 0.2f;
        Debug.Log($"[DiagV2] t={Time.time:F2} pos={chassis.position:F3} vel={chassis.velocity:F3} angVel={chassis.angularVelocity:F3} " +
                  $"VRef={planner.VRef:F3} OmegaRef={planner.OmegaRef:F3}");
    }
}
