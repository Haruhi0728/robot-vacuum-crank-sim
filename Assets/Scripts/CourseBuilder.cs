using UnityEngine;

/// <summary>
/// Builds the S-crank course (floor, walls, start/goal trigger lines) purely from
/// code using SimConfig's coordinates. No manual scene authoring required.
/// </summary>
public static class CourseBuilder
{
    public class Result
    {
        public Transform Root;
        public Collider StartTrigger;
        public Collider GoalTrigger;
    }

    // floorFriction defaults to V1's zero-friction workaround (see RobotFactory.
    // WheelFloorFriction) to keep the original scene's behavior unchanged; V2 passes a
    // real, non-zero PhysicMaterial since its wheels rely on genuine friction for traction.
    public static Result Build(PhysicMaterial floorFriction = null)
    {
        var root = new GameObject("Course").transform;

        var wallMat = NewMaterial(new Color(0.55f, 0.55f, 0.6f));
        var floorMat = NewMaterial(new Color(0.85f, 0.85f, 0.85f));

        BuildFloor(root, floorMat, floorFriction ?? RobotFactory.WheelFloorFriction());
        BuildOuterWalls(root, wallMat);
        BuildObstacleBlocks(root, wallMat);

        var result = new Result { Root = root };
        result.StartTrigger = BuildLineTrigger(root, "StartLine", SimConfig.StartLineX,
            SimConfig.Row1ZMin, SimConfig.Row1ZMax, LineTrigger.Role.Start, Color.red);
        result.GoalTrigger = BuildLineTrigger(root, "GoalLine", SimConfig.GoalLineX,
            SimConfig.Row3ZMin, SimConfig.Row3ZMax, LineTrigger.Role.Goal, Color.green);

        return result;
    }

    static Material NewMaterial(Color c)
    {
        var shader = Shader.Find("Standard") ?? Shader.Find("Diffuse");
        var mat = new Material(shader);
        mat.color = c;
        return mat;
    }

    static void BuildFloor(Transform root, Material mat, PhysicMaterial friction)
    {
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.SetParent(root);
        float cx = SimConfig.CourseWidth * 0.5f;
        float cz = SimConfig.CourseHeight * 0.5f;
        floor.transform.localPosition = new Vector3(cx, -0.05f, cz);
        floor.transform.localScale = new Vector3(SimConfig.CourseWidth + SimConfig.WallThickness * 2f, 0.1f, SimConfig.CourseHeight + SimConfig.WallThickness * 2f);
        floor.GetComponent<Renderer>().material = mat;
        floor.GetComponent<Collider>().material = friction;
    }

    // Axis-aligned box wall spanning [xMin,xMax] x [zMin,zMax], full wall height.
    static void BuildWallBox(Transform root, string name, float xMin, float xMax, float zMin, float zMax, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(root);
        float cx = (xMin + xMax) * 0.5f;
        float cz = (zMin + zMax) * 0.5f;
        float sx = Mathf.Max(xMax - xMin, 0.001f);
        float sz = Mathf.Max(zMax - zMin, 0.001f);
        go.transform.localPosition = new Vector3(cx, SimConfig.WallHeight * 0.5f, cz);
        go.transform.localScale = new Vector3(sx, SimConfig.WallHeight, sz);
        go.GetComponent<Renderer>().material = mat;
        go.AddComponent<WallMarker>();
    }

    static void BuildOuterWalls(Transform root, Material mat)
    {
        float t = SimConfig.WallThickness;
        float w = SimConfig.CourseWidth;
        float h = SimConfig.CourseHeight;

        // Left wall (x = 0), with a gap for nothing (outer perimeter is solid except for
        // the start/goal openings, which are on the same outer edge but at floor level
        // only conceptually; physically the course is fully enclosed).
        BuildWallBox(root, "Wall_Left", -t, 0f, -t, h + t, mat);
        BuildWallBox(root, "Wall_Right", w, w + t, -t, h + t, mat);
        BuildWallBox(root, "Wall_Bottom", -t, w + t, -t, 0f, mat);
        BuildWallBox(root, "Wall_Top", -t, w + t, h, h + t, mat);
    }

    static void BuildObstacleBlocks(Transform root, Material mat)
    {
        // Between row1 and row2: solid everywhere except the connector A column (left).
        BuildWallBox(root, "ObstacleA", SimConfig.ConnAXMax, SimConfig.CourseWidth, SimConfig.ConnAZMin, SimConfig.ConnAZMax, mat);

        // Between row2 and row3: solid everywhere except the connector B column (right).
        BuildWallBox(root, "ObstacleB", 0f, SimConfig.ConnBXMin, SimConfig.ConnBZMin, SimConfig.ConnBZMax, mat);
    }

    static Collider BuildLineTrigger(Transform root, string name, float x, float zMin, float zMax, LineTrigger.Role role, Color color)
    {
        float cz = (zMin + zMax) * 0.5f;
        float sz = Mathf.Max(zMax - zMin, 0.001f);

        // Detection volume: invisible (no renderer at all), tall enough to reliably
        // catch the robot's collider regardless of any tilt, but purely functional.
        var go = new GameObject(name);
        go.transform.SetParent(root);
        go.transform.localPosition = new Vector3(x, 0.6f, cz);
        var col = go.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(0.05f, 1.2f, sz);

        var lt = go.AddComponent<LineTrigger>();
        lt.role = role;

        // Visual: a thin marking painted flat on the floor, like a real start/finish
        // line, instead of a tall vertical panel that reads as (and hides the robot
        // behind) a wall.
        var mark = GameObject.CreatePrimitive(PrimitiveType.Cube);
        mark.name = name + "_FloorMark";
        mark.transform.SetParent(root);
        mark.transform.localPosition = new Vector3(x, 0.006f, cz);
        mark.transform.localScale = new Vector3(0.06f, 0.012f, sz);
        Object.Destroy(mark.GetComponent<Collider>());
        var mat = NewMaterial(color);
        mark.GetComponent<Renderer>().material = mat;

        return col;
    }
}
