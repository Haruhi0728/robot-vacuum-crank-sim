using UnityEngine;

public class LineTrigger : MonoBehaviour
{
    public enum Role { Start, Goal }
    public Role role;

    static bool IsRobot(Collider other)
    {
        return other.attachedRigidbody != null && other.attachedRigidbody.GetComponent<RobotMarker>() != null;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!IsRobot(other)) return;
        if (role == Role.Start)
            RaceTimer.Instance.StartTimer();
    }

    void OnTriggerExit(Collider other)
    {
        if (!IsRobot(other)) return;
        if (role == Role.Goal && RaceTimer.Instance.IsRunning)
            RaceTimer.Instance.StopTimer();
    }
}
