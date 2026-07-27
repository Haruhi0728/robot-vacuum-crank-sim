using UnityEngine;

/// <summary>
/// Entry point: builds the entire scene (lighting, camera, course, robot, controllers)
/// purely from code as soon as Play starts. The .unity scene file itself can stay empty -
/// everything here is reproducible from source control alone.
/// </summary>
public static class Bootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        Time.fixedDeltaTime = SimConfig.FixedTimestep;
        Physics.gravity = new Vector3(0f, -9.81f, 0f);

        BuildLighting();
        var course = CourseBuilder.Build();
        BuildCamera();

        // Spawn with a tiny gap above the floor rather than exactly flush - starting in
        // exact zero-gap contact was causing a large initial penetration-correction pop
        // that seemed to leave the contact in a persistently "stuck" friction-anchored
        // state. A brief, clean drop-and-settle avoids that.
        Vector3 spawnPos = new Vector3(SimConfig.Waypoints[0].x, 0.02f, SimConfig.Waypoints[0].y);
        var robot = RobotFactory.Create(spawnPos, SimConfig.SpawnRotation);

        var raceTimer = new GameObject("RaceTimer").AddComponent<RaceTimer>();

        var kinematics = robot.Root.gameObject.AddComponent<KinematicsMonitor>();
        kinematics.cameraHeadTop = robot.CameraHead;

        var planner = robot.Root.gameObject.AddComponent<TrajectoryPlanner>();
        planner.body = robot.Body;

        var drive = robot.Root.gameObject.AddComponent<DifferentialDriveController>();
        drive.planner = planner;
        drive.wheelLeft = robot.WheelLeft;
        drive.wheelRight = robot.WheelRight;

        robot.Root.gameObject.AddComponent<RunValidator>();

        var logger = new GameObject("DataLogger").AddComponent<DataLogger>();
        logger.kinematics = kinematics;
        logger.raceTimer = raceTimer;

        var hud = new GameObject("DebugHUD").AddComponent<DebugHUD>();
        hud.kinematics = kinematics;
        hud.raceTimer = raceTimer;
    }

    static void BuildLighting()
    {
        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.45f);
    }

    static void BuildCamera()
    {
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;

        float cx = SimConfig.CourseWidth * 0.5f;
        float cz = SimConfig.CourseHeight * 0.5f;
        camGo.transform.position = new Vector3(cx, 6f, cz);
        camGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        cam.orthographicSize = SimConfig.CourseHeight * 0.5f + 0.3f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 20f;

        camGo.AddComponent<AudioListener>();
    }
}
