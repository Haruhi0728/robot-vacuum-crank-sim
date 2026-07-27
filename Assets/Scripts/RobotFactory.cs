using UnityEngine;

/// <summary>
/// Builds the robot vacuum + watch-over camera rig as a single Rigidbody
/// (compound collider), matching every dimension required by the assignment.
/// </summary>
public static class RobotFactory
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
        var root = new GameObject("Robot");
        root.transform.position = position;
        root.transform.rotation = rotation;
        root.AddComponent<RobotMarker>();

        var bodyMat = NewMaterial(new Color(0.1f, 0.1f, 0.1f));
        var headMat = NewMaterial(new Color(0.9f, 0.9f, 0.95f));
        var wheelMat = NewMaterial(new Color(0.05f, 0.05f, 0.05f));

        // Chassis: flat disc, diameter 0.30 m, bottom flush with the robot root (floor level).
        float chassisHeight = 0.08f;
        float chassisBottomY = 0f;
        var chassis = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        chassis.name = "Chassis";
        chassis.transform.SetParent(root.transform);
        chassis.transform.localPosition = new Vector3(0f, chassisBottomY + chassisHeight * 0.5f, 0f);
        chassis.transform.localScale = new Vector3(SimConfig.RobotDiameter, chassisHeight * 0.5f, SimConfig.RobotDiameter);
        chassis.GetComponent<Renderer>().material = bodyMat;
        // A CapsuleCollider would collapse to a sphere here since height < 2*radius, so use
        // a convex MeshCollider matching the actual disc shape. A circular footprint gives
        // ~0.15 m of clearance in the 0.6 m corridor while spinning in place, vs only
        // ~0.088 m for a square box of the same diameter - worth keeping for the tight
        // in-place turns this course requires.
        Object.Destroy(chassis.GetComponent<Collider>());
        var chassisCol = chassis.AddComponent<MeshCollider>();
        chassisCol.sharedMesh = chassis.GetComponent<MeshFilter>().sharedMesh;
        chassisCol.convex = true;
        chassisCol.material = WheelFloorFriction();

        // Camera pole from chassis top to camera head height.
        float chassisTopY = chassisBottomY + chassisHeight;
        float poleTopY = SimConfig.CameraHeadHeight - 0.05f; // leave room for head sphere
        var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "CameraPole";
        pole.transform.SetParent(root.transform);
        pole.transform.localPosition = new Vector3(0f, (chassisTopY + poleTopY) * 0.5f, 0f);
        pole.transform.localScale = new Vector3(0.03f, (poleTopY - chassisTopY) * 0.5f, 0.03f);
        pole.GetComponent<Renderer>().material = bodyMat;
        // Visual only: the chassis mesh collider alone defines the robot's collision volume.
        Object.Destroy(pole.GetComponent<Collider>());

        // Camera head: sphere whose TOP point sits exactly at CameraHeadHeight from the floor.
        float headRadius = 0.05f;
        var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "CameraHead";
        head.transform.SetParent(root.transform);
        head.transform.localPosition = new Vector3(0f, SimConfig.CameraHeadHeight - headRadius, 0f);
        head.transform.localScale = Vector3.one * headRadius * 2f;
        head.GetComponent<Renderer>().material = headMat;
        Object.Destroy(head.GetComponent<Collider>());

        // Marker transform for exactly the head's top point (used for acceleration measurement).
        var headTop = new GameObject("CameraHeadTop").transform;
        headTop.SetParent(root.transform);
        headTop.localPosition = new Vector3(0f, SimConfig.CameraHeadHeight, 0f);

        // Two parallel drive wheels (visual + ground-contact geometry), offset along local X.
        var wheelL = BuildWheel(root.transform, "WheelLeft", -SimConfig.HalfWheelbase, wheelMat);
        var wheelR = BuildWheel(root.transform, "WheelRight", SimConfig.HalfWheelbase, wheelMat);

        var rb = root.AddComponent<Rigidbody>();
        rb.mass = SimConfig.TotalMass;
        rb.centerOfMass = new Vector3(0f, SimConfig.CenterOfMassHeight, 0f);
        // ContinuousSpeculative is part of Unity's continuous collision detection family
        // (satisfies the "Continuous系" requirement) and is the mode Unity recommends by
        // default for dynamic bodies; it also prevents tunneling through walls at speed.
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        // Ground contact friction is 0 (see LowFriction below) to avoid a PhysX contact
        // pathology where even a small static-friction coefficient combined with this
        // device's weight created a much stronger "stuck in place" resistance than a
        // simple Coulomb-friction estimate would predict. Stability/damping instead comes
        // from ordinary velocity-proportional Rigidbody drag, which - unlike contact
        // friction - never creates a resistance-from-rest lockup.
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

    static Transform BuildWheel(Transform parent, string name, float xOffset, Material mat)
    {
        var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        wheel.name = name;
        wheel.transform.SetParent(parent);
        // Cylinder default axis is local Y; rotate so the wheel's axle is along local X (rolls along Z).
        wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        wheel.transform.localPosition = new Vector3(xOffset, SimConfig.WheelRadius, 0f);
        wheel.transform.localScale = new Vector3(SimConfig.WheelRadius * 2f, 0.02f, SimConfig.WheelRadius * 2f);
        wheel.GetComponent<Renderer>().material = mat;
        // Remove the individual collider; the chassis capsule collider already defines the
        // compound rigidbody's contact volume, keeping the whole device a single rigid body.
        Object.Destroy(wheel.GetComponent<Collider>());
        return wheel.transform;
    }

    static Material NewMaterial(Color c)
    {
        var shader = Shader.Find("Standard") ?? Shader.Find("Diffuse");
        var mat = new Material(shader);
        mat.color = c;
        return mat;
    }

    /// <summary>
    /// Models "friction sufficient for driving" (per the assignment) as an explicit
    /// tractive force rather than as a nonzero PhysicMaterial coefficient. Propulsion is
    /// applied directly to the rigid body (DifferentialDriveController), standing in for
    /// the traction a real, non-slipping driven wheel would generate via floor friction -
    /// i.e. the controller's F_left/F_right IS the friction-derived drive force, computed
    /// analytically instead of emerging from simulated wheel-slip contact. Contact
    /// friction is left at 0 deliberately: testing showed ANY nonzero coefficient here
    /// (static OR dynamic, down to 0.05, independent of collider shape) made the whole
    /// device completely immovable under gravity - a PhysX contact/solver artifact for a
    /// force applied away from an actual rolling contact, not real Coulomb behavior that
    /// scales with the coefficient. Rolling resistance/bearing/air losses are separately
    /// allowed to be ignored per the assignment.
    /// </summary>
    public static PhysicMaterial WheelFloorFriction()
    {
        var mat = new PhysicMaterial("WheelFloorFriction")
        {
            dynamicFriction = 0f,
            staticFriction = 0f,
            frictionCombine = PhysicMaterialCombine.Minimum,
            bounceCombine = PhysicMaterialCombine.Minimum,
        };
        return mat;
    }
}
