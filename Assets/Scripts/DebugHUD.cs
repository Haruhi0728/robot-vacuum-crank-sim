using UnityEngine;

/// <summary>On-screen live telemetry, useful both for verification and for the recorded video.</summary>
public class DebugHUD : MonoBehaviour
{
    public KinematicsMonitor kinematics;
    public RaceTimer raceTimer;

    GUIStyle style;

    void OnGUI()
    {
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label);
            style.fontSize = 20;
            style.normal.textColor = Color.white;
        }

        string status = raceTimer.Invalidated ? $"INVALID: {raceTimer.InvalidReason}"
            : raceTimer.HasFinished ? "FINISHED"
            : raceTimer.IsRunning ? "RUNNING"
            : "WAITING FOR START LINE";

        string text =
            $"Status: {status}\n" +
            $"Time: {raceTimer.ElapsedTime:F2} s\n" +
            $"Speed: {kinematics.CurrentSpeed:F3} m/s (max {kinematics.MaxSpeed:F3})\n" +
            $"Horizontal accel @ camera head: {kinematics.CurrentHorizontalAccel:F3} m/s^2 (max {kinematics.MaxHorizontalAccel:F3})\n" +
            $"Yaw rate: {kinematics.CurrentYawRate * Mathf.Rad2Deg:F1} deg/s\n" +
            $"Jerk: {kinematics.CurrentJerk:F3} m/s^3\n" +
            $"Fixed Timestep: {Time.fixedDeltaTime * 1000f:F1} ms";

        GUI.Box(new Rect(10, 10, 480, 150), GUIContent.none);
        GUI.Label(new Rect(20, 15, 460, 150), text, style);
    }
}
