using UnityEngine;

/// <summary>Minimal, reusable PID controller with output clamping and anti-windup.</summary>
public class PidController
{
    public float Kp, Ki, Kd;
    public float OutputMin = float.NegativeInfinity;
    public float OutputMax = float.PositiveInfinity;

    float integral;
    float prevError;
    bool hasPrev;

    public PidController(float kp, float ki, float kd)
    {
        Kp = kp; Ki = ki; Kd = kd;
    }

    public void Reset()
    {
        integral = 0f;
        hasPrev = false;
    }

    public float Step(float error, float dt)
    {
        integral += error * dt;
        float derivative = hasPrev ? (error - prevError) / dt : 0f;
        prevError = error;
        hasPrev = true;

        float output = Kp * error + Ki * integral + Kd * derivative;
        float clamped = Mathf.Clamp(output, OutputMin, OutputMax);

        // Simple anti-windup: stop integrating further in the direction that is saturating.
        if (!Mathf.Approximately(output, clamped))
            integral -= error * dt;

        return clamped;
    }
}
