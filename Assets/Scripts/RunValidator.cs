using UnityEngine;

/// <summary>
/// Watches for the disqualification conditions from the assignment: hitting a wall,
/// leaving the course bounds, or tipping over.
/// </summary>
public class RunValidator : MonoBehaviour
{
    const float TipAngleLimitDeg = 35f;
    const float BoundsMargin = 0.5f;

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.GetComponent<WallMarker>() != null)
        {
            RaceTimer.Instance?.Invalidate($"Collided with wall '{collision.gameObject.name}'");
        }
    }

    void FixedUpdate()
    {
        if (RaceTimer.Instance == null || RaceTimer.Instance.Invalidated) return;

        float tiltAngle = Vector3.Angle(transform.up, Vector3.up);
        if (tiltAngle > TipAngleLimitDeg)
        {
            RaceTimer.Instance.Invalidate($"Device tipped over ({tiltAngle:F1} deg)");
            return;
        }

        Vector3 p = transform.position;
        if (p.x < -BoundsMargin || p.x > SimConfig.CourseWidth + BoundsMargin ||
            p.z < -BoundsMargin || p.z > SimConfig.CourseHeight + BoundsMargin)
        {
            RaceTimer.Instance.Invalidate("Device moved outside the course bounds");
        }
    }
}
