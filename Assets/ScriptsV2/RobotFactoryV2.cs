using UnityEngine;

/// <summary>
/// V2: same robot vacuum + camera dimensions as V1, built with V1's proven flat-disc
/// single-Rigidbody design (chassis MeshCollider resting directly on the floor, no
/// suspension, no per-wheel physics) rather than WheelCollider.
///
/// An earlier version of V2 drove via two WheelCollider components to get genuine
/// PhysX wheel/friction simulation. That surfaced a long chain of distinct instabilities
/// (suspension bounce, intermittent loss of ground contact, RPM-control-loop chatter,
/// pivot-turn skidding) - each fixed in turn, but the fixes kept revealing the next one,
/// and the system remained highly sensitive to small parameter/timing changes even after
/// achieving one full clean completion. Given the requirement that the run reliably
/// finish every time, WheelCollider's own internal suspension/slip simulation - the
/// source of all of that fragility - has been removed entirely. Real, non-zero friction
/// is instead honored analytically: DifferentialDriveControllerV2 computes the maximum
/// available propulsive force as (frictionCoefficient * weight) and clamps the applied
/// force to that ceiling, the same technique used for the assignment's own accel limit.
/// </summary>
public static class RobotFactoryV2
{
    public class Result
    {
        public Transform Root;
        public Rigidbody Body;
        public Transform CameraHead;
        public Transform WheelLeft;
        public Transform WheelRight;
    }

    public static Result Create(Vector3 position, Quaternion rotation)
    {
        var root = new GameObject("RobotV2");
        root.transform.position = position;
        root.transform.rotation = rotation;
        root.AddComponent<RobotMarker>();

        var bodyMat = NewMaterial(new Color(0.1f, 0.15f, 0.35f));
        var headMat = NewMaterial(new Color(0.9f, 0.9f, 0.95f));
        var wheelMat = NewMaterial(new Color(0.05f, 0.05f, 0.05f));

        // Chassis: flat disc, diameter 0.30 m, bottom flush with the robot root (floor
        // level) - identical geometry to V1's RobotFactory.
        float chassisHeight = 0.08f;
        float chassisBottomY = 0f;
        var chassis = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        chassis.name = "Chassis";
        chassis.transform.SetParent(root.transform, false);
        chassis.transform.localPosition = new Vector3(0f, chassisBottomY + chassisHeight * 0.5f, 0f);
        chassis.transform.localScale = new Vector3(SimConfig.RobotDiameter, chassisHeight * 0.5f, SimConfig.RobotDiameter);
        chassis.GetComponent<Renderer>().material = bodyMat;
        Object.DestroyImmediate(chassis.GetComponent<Collider>());
        var chassisCol = chassis.AddComponent<MeshCollider>();
        chassisCol.sharedMesh = chassis.GetComponent<MeshFilter>().sharedMesh;
        chassisCol.convex = true;
        // 0 contact friction, same as V1 - see RobotFactory.WheelFloorFriction's own notes
        // on why any nonzero PhysicMaterial coefficient here (independent of magnitude)
        // caused total immobility when force is applied away from the actual contact
        // point. Real friction is instead honored analytically by the drive controller.
        chassisCol.material = RobotFactory.WheelFloorFriction();

        float chassisTopY = chassisBottomY + chassisHeight;
        float poleTopY = SimConfig.CameraHeadHeight - 0.05f;
        var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "CameraPole";
        pole.transform.SetParent(root.transform, false);
        pole.transform.localPosition = new Vector3(0f, (chassisTopY + poleTopY) * 0.5f, 0f);
        pole.transform.localScale = new Vector3(0.03f, (poleTopY - chassisTopY) * 0.5f, 0.03f);
        pole.GetComponent<Renderer>().material = bodyMat;
        Object.DestroyImmediate(pole.GetComponent<Collider>());

        float headRadius = 0.05f;
        var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "CameraHead";
        head.transform.SetParent(root.transform, false);
        head.transform.localPosition = new Vector3(0f, SimConfig.CameraHeadHeight - headRadius, 0f);
        head.transform.localScale = Vector3.one * headRadius * 2f;
        head.GetComponent<Renderer>().material = headMat;
        Object.DestroyImmediate(head.GetComponent<Collider>());

        var headTop = new GameObject("CameraHeadTop").transform;
        headTop.SetParent(root.transform, false);
        headTop.localPosition = new Vector3(0f, SimConfig.CameraHeadHeight, 0f);

        // Cosmetic wheels only (no WheelCollider, no independent physics) - the disc
        // chassis's own MeshCollider is the robot's entire contact volume, exactly as V1.
        var wheelL = BuildWheelVisual(root.transform, "WheelLeft", -SimConfig.HalfWheelbase, wheelMat);
        var wheelR = BuildWheelVisual(root.transform, "WheelRight", SimConfig.HalfWheelbase, wheelMat);

        var rb = root.AddComponent<Rigidbody>();
        rb.mass = SimConfig.TotalMass;
        rb.centerOfMass = new Vector3(0f, SimConfig.CenterOfMassHeight, 0f);
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        rb.drag = 1.0f;
        rb.angularDrag = 2.0f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        return new Result
        {
            Root = root.transform,
            Body = rb,
            CameraHead = headTop,
            WheelLeft = wheelL,
            WheelRight = wheelR,
        };
    }

    static Transform BuildWheelVisual(Transform parent, string name, float xOffset, Material mat)
    {
        var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        wheel.name = name;
        wheel.transform.SetParent(parent, false);
        wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        wheel.transform.localPosition = new Vector3(xOffset, SimConfig.WheelRadius, 0f);
        wheel.transform.localScale = new Vector3(SimConfig.WheelRadius * 2f, 0.02f, SimConfig.WheelRadius * 2f);
        wheel.GetComponent<Renderer>().material = mat;
        Object.DestroyImmediate(wheel.GetComponent<Collider>());
        return wheel.transform;
    }

    static Material NewMaterial(Color c)
    {
        var shader = Shader.Find("Standard") ?? Shader.Find("Diffuse");
        var mat = new Material(shader);
        mat.color = c;
        return mat;
    }
}
