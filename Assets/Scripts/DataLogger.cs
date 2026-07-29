using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// Records the time series required by the report (time, speed, horizontal acceleration,
/// yaw rate, jerk) between the start-line and goal-line events, then writes a CSV plus a
/// human-readable summary to <ProjectRoot>/SimResults/.
/// </summary>
public class DataLogger : MonoBehaviour
{
    public KinematicsMonitor kinematics;
    public RaceTimer raceTimer;
    public string outputDirName = "SimResults"; // V2 points this at "SimResultsV2" instead

    struct Sample
    {
        public float t, speed, accel, yawRate, jerk;
    }

    readonly List<Sample> samples = new List<Sample>();
    bool recording;
    float tRecordStart;

    void Start()
    {
        // Fields are assigned by Bootstrap right after AddComponent, which runs before
        // this Start() call, so raceTimer/kinematics are guaranteed to be non-null here.
        raceTimer.OnStart += HandleStart;
        raceTimer.OnStop += HandleStop;
    }

    void OnDestroy()
    {
        if (raceTimer == null) return;
        raceTimer.OnStart -= HandleStart;
        raceTimer.OnStop -= HandleStop;
    }

    void HandleStart()
    {
        samples.Clear();
        kinematics.ResetStats();
        recording = true;
        tRecordStart = Time.time;
    }

    void HandleStop()
    {
        recording = false;
        WriteResults();
    }

    void FixedUpdate()
    {
        if (!recording) return;
        samples.Add(new Sample
        {
            t = Time.time - tRecordStart,
            speed = kinematics.CurrentSpeed,
            accel = kinematics.CurrentHorizontalAccel,
            yawRate = kinematics.CurrentYawRate,
            jerk = kinematics.CurrentJerk,
        });
    }

    void WriteResults()
    {
        string dir = Path.Combine(Application.dataPath, "..", outputDirName);
        Directory.CreateDirectory(dir);

        var csv = new StringBuilder();
        csv.AppendLine("time_s,speed_mps,horizontal_accel_mps2,yaw_rate_radps,jerk_mps3");
        foreach (var s in samples)
        {
            csv.AppendLine(string.Join(",",
                s.t.ToString("F4", CultureInfo.InvariantCulture),
                s.speed.ToString("F5", CultureInfo.InvariantCulture),
                s.accel.ToString("F5", CultureInfo.InvariantCulture),
                s.yawRate.ToString("F5", CultureInfo.InvariantCulture),
                s.jerk.ToString("F5", CultureInfo.InvariantCulture)));
        }
        File.WriteAllText(Path.Combine(dir, "run_timeseries.csv"), csv.ToString());

        var summary = new StringBuilder();
        summary.AppendLine("{");
        summary.AppendLine($"  \"completion_time_s\": {raceTimer.ElapsedTime.ToString("F4", CultureInfo.InvariantCulture)},");
        summary.AppendLine($"  \"fixed_timestep_s\": {Time.fixedDeltaTime.ToString("F5", CultureInfo.InvariantCulture)},");
        summary.AppendLine($"  \"max_horizontal_accel_mps2\": {kinematics.MaxHorizontalAccel.ToString("F5", CultureInfo.InvariantCulture)},");
        summary.AppendLine($"  \"avg_horizontal_accel_mps2\": {kinematics.AverageHorizontalAccel.ToString("F5", CultureInfo.InvariantCulture)},");
        summary.AppendLine($"  \"max_speed_mps\": {kinematics.MaxSpeed.ToString("F5", CultureInfo.InvariantCulture)},");
        summary.AppendLine($"  \"max_yaw_rate_radps\": {kinematics.MaxYawRateAbs.ToString("F5", CultureInfo.InvariantCulture)},");
        summary.AppendLine($"  \"max_jerk_mps3\": {kinematics.MaxJerk.ToString("F5", CultureInfo.InvariantCulture)},");
        summary.AppendLine($"  \"invalidated\": {(raceTimer.Invalidated ? "true" : "false")},");
        summary.AppendLine($"  \"invalid_reason\": \"{raceTimer.InvalidReason}\"");
        summary.AppendLine("}");
        File.WriteAllText(Path.Combine(dir, "run_summary.json"), summary.ToString());

        Debug.Log($"[DataLogger] Wrote {samples.Count} samples to {dir}");
    }
}
