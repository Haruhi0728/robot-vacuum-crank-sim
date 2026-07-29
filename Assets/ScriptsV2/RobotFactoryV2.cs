using UnityEngine;

/// <summary>
/// V2: builds the same robot vacuum + camera dimensions as V1, but drives via two
/// WheelCollider components (Unity's purpose-built wheel/friction physics) instead of
/// V1's force injected straight into the chassis body. This lets the wheel/floor contact
/// use real, non-zero friction ("摩擦が存在するものとし") with genuine slip-based
/// traction, while keeping a SINGLE Rigidbody for the whole device (unlike an earlier
/// attempt with two independent wheel Rigidbodies connected by HingeJoints, which turned
/// out to have a persistent, hard-to-damp yaw coupling oscillation between the two
/// separate bodies - WheelCollider applies its forces directly to one parent Rigidbody,
/// avoiding that coupling entirely).
/// </summary>
public static class RobotFactoryV2
{
    public class Result
    {
        public Transform Root;
        public Rigidbody ChassisBody;
        public WheelCollider WheelLeft;
        public WheelCollider WheelRight;
        public Transform CameraHead;
    }

    public static Result Create(Vector3 position, Quaternion rotation)
    {
        var root = new GameObject("RobotV2");
        root.transform.rotation = rotation;
        // RobotMarker must live on the same GameObject as the Rigidbody (LineTrigger looks
        // up other.attachedRigidbody.GetComponent<RobotMarker>(), and attachedRigidbody
        // always resolves to whichever ancestor actually owns the Rigidbody) - that is
        // "root" here, not "chassis".
        root.AddComponent<RobotMarker>();

        var bodyMat = NewMaterial(new Color(0.1f, 0.15f, 0.35f));
        var headMat = NewMaterial(new Color(0.9f, 0.9f, 0.95f));
        var wheelMat = NewMaterial(new Color(0.05f, 0.05f, 0.05f));

        float wheelRadius = SimConfig.WheelRadius;
        // A small suspension travel (previously 0.03) leaves almost no slack for the
        // wheel's ground-contact raycast to tolerate even minor chassis pitch/roll -
        // observed as frequent, seemingly speed-independent grounded=False flicker on
        // both wheels simultaneously, during which there is zero ground contact and thus
        // zero friction, so the chassis simply coasts at whatever speed it already had
        // (motor torque has nothing to push against). Much more suspension slack gives
        // the raycast far more tolerance for small attitude changes.
        float suspensionTravel = 0.12f;
        // Chassis floats above the floor - WheelCollider's own suspension (not the
        // chassis's collider) is what actually touches the ground here.
        float chassisBottomY = wheelRadius;
        float chassisHeight = 0.08f;

        // WheelCollider casts its contact ray straight down from the axle, reaching at
        // most (radius + suspensionDistance). For the floor (world Y=0) to actually be
        // within reach, axleY must be <= radius + suspensionDistance; placing it at
        // radius + half the travel leaves margin on both ends (room to droop further down
        // AND room to compress up under load) instead of sitting right at the reach limit.
        float wheelAxleLocalY = wheelRadius + suspensionTravel * 0.5f;
        root.transform.position = position;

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
        // Only used for wall-contact detection; the chassis floats clear of the floor.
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

        // The Rigidbody lives on "root" (scale always 1,1,1), NOT on "chassis" (which has
        // a non-uniform visual scale for the disc mesh). WheelCollider needs to be a
        // DESCENDANT of the Rigidbody it should push on (it walks up the hierarchy
        // looking for one) and also needs an UNSCALED ancestor chain, since WheelCollider
        // 's radius/suspension are interpreted through the transform's lossy scale - under
        // "chassis" they would have been badly distorted by its (0.3, 0.04, 0.3) scale.
        var rootRb = root.AddComponent<Rigidbody>();
        rootRb.mass = SimConfig.TotalMass;
        rootRb.centerOfMass = new Vector3(0f, SimConfig.CenterOfMassHeight, 0f);
        rootRb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        // WheelCollider necessarily applies drive force at ground level, ~0.46m below the
        // required 0.5m center-of-mass height, which creates a real pitch/wheelie torque
        // on this tall, narrow (0.24m track, no front/back wheel spacing) device even at
        // low drive torque. Angular drag directly resists that runaway pitch/roll rotation
        // (in addition to the disc edge eventually catching the ground) without fighting
        // the deliberate, actively-driven yaw turns nearly as much, since those are
        // continuously re-driven by the controller against the drag each step.
        rootRb.angularDrag = 8f;

        var wheelL = BuildWheel(root.transform, "WheelLeft", -SimConfig.HalfWheelbase, wheelAxleLocalY, wheelRadius, suspensionTravel, wheelMat);
        var wheelR = BuildWheel(root.transform, "WheelRight", SimConfig.HalfWheelbase, wheelAxleLocalY, wheelRadius, suspensionTravel, wheelMat);

        // Two driven wheels alone are only stable in roll, not pitch (nothing stops the
        // chassis rotating about the axle line) - exactly the tip/yaw-kick instability
        // seen in testing (a wheel intermittently unweighting and losing contact whenever
        // the chassis pitches even slightly, which then kicks the yaw via the asymmetric
        // traction that remains). Real robot vacuums solve this the same way: passive
        // caster wheels fore and aft of the drive wheels for genuine 4-point ground
        // support. Modeled here as simple frictionless SphereColliders (not WheelColliders
        // - they carry no drive torque and must not resist turning) fixed directly to the
        // chassis, well within the 0.30m body footprint.
        BuildCaster(root.transform, "CasterFront", 0.10f);
        BuildCaster(root.transform, "CasterRear", -0.10f);

        return new Result
        {
            Root = root.transform,
            ChassisBody = rootRb,
            WheelLeft = wheelL,
            WheelRight = wheelR,
            CameraHead = headTop,
        };
    }

    static WheelCollider BuildWheel(Transform parent, string name, float xOffset, float axleY, float radius, float suspensionTravel, Material mat)
    {
        var wheelGo = new GameObject(name);
        wheelGo.transform.SetParent(parent, false);
        wheelGo.transform.localPosition = new Vector3(xOffset, axleY, 0f);

        var wc = wheelGo.AddComponent<WheelCollider>();
        wc.radius = radius;
        wc.suspensionDistance = suspensionTravel;
        // A VERY stiff spring (previously 40000) at a 100Hz fixed timestep is itself a
        // classic recipe for numerical instability (explicit spring-damper integration
        // needs the timestep small relative to the spring's natural frequency, and 40000
        // N/m pushes that frequency far too high for 0.01s) - that's the likely actual
        // cause of the violent bouncing observed, not softness. Moderate stiffness with
        // heavy (near-critical) damping instead.
        var spring = wc.suspensionSpring;
        spring.spring = 1500f;
        spring.damper = 800f;
        spring.targetPosition = 0f; // default: fully extended when airborne, no forced mid-travel rest state
        wc.suspensionSpring = spring;
        wc.mass = 1.0f;

        // High-stiffness friction curves: this is a precision low-speed indoor device,
        // not a drifting race car - we want minimal slip and crisp, predictable traction.
        var forward = wc.forwardFriction;
        forward.extremumSlip = 0.2f;
        forward.extremumValue = 1f;
        forward.asymptoteSlip = 0.5f;
        forward.asymptoteValue = 0.8f;
        forward.stiffness = 3f;
        wc.forwardFriction = forward;

        var sideways = wc.sidewaysFriction;
        sideways.extremumSlip = 0.2f;
        sideways.extremumValue = 1f;
        sideways.asymptoteSlip = 0.5f;
        sideways.asymptoteValue = 0.8f;
        sideways.stiffness = 3f;
        wc.sidewaysFriction = sideways;

        // Purely cosmetic visual roller (WheelCollider itself has no mesh/renderer).
        var visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        visual.name = name + "_Visual";
        visual.transform.SetParent(wheelGo.transform, false);
        visual.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        visual.transform.localScale = new Vector3(radius * 2f, 0.02f, radius * 2f);
        visual.GetComponent<Renderer>().material = mat;
        Object.DestroyImmediate(visual.GetComponent<Collider>());

        return wc;
    }

    static void BuildCaster(Transform parent, string name, float zOffset)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        float casterRadius = 0.025f;
        go.transform.localPosition = new Vector3(0f, casterRadius, zOffset);

        var col = go.AddComponent<SphereCollider>();
        col.radius = casterRadius;
        col.material = RobotFactory.WheelFloorFriction(); // 0/0 friction: support only, no drive/turn resistance
    }

    static Material NewMaterial(Color c)
    {
        var shader = Shader.Find("Standard") ?? Shader.Find("Diffuse");
        var mat = new Material(shader);
        mat.color = c;
        return mat;
    }
}
