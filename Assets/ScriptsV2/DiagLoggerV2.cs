using UnityEngine;

// Temporary diagnostic-only component for V2 debugging.
public class DiagLoggerV2 : MonoBehaviour
{
    public Rigidbody chassis;
    public WheelCollider wheelLeft;
    public WheelCollider wheelRight;
    public TrajectoryPlannerV2 planner;
    public WheelDriveControllerV2 drive;

    float nextLog;

    void Update()
    {
        if (Time.time < nextLog) return;
        nextLog = Time.time + 0.2f;
        Debug.Log($"[DiagV2] t={Time.time:F2} pos={chassis.position:F3} vel={chassis.velocity:F3} angVel={chassis.angularVelocity:F3} " +
                  $"VRef={planner.VRef:F3} OmegaRef={planner.OmegaRef:F3} " +
                  $"targetL={drive.LastTargetRpmLeft:F1} errL={drive.LastErrorLeft:F1} " +
                  $"wL_rpm={wheelLeft.rpm:F1} wR_rpm={wheelRight.rpm:F1} torqueL={wheelLeft.motorTorque:F2} torqueR={wheelRight.motorTorque:F2} " +
                  $"grounded=({wheelLeft.isGrounded},{wheelRight.isGrounded})");
    }
}
