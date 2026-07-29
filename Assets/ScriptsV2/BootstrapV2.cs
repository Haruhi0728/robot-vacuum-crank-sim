using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// V2 experiment entry point (separate from Bootstrap.cs/V1, which is left untouched as
/// the known-good fallback). Same course, camera setup, timing/validation/logging as V1,
/// but the robot is built by RobotFactoryV2 (real driven wheels) and driven by
/// WheelDriveControllerV2 + TrajectoryPlannerV2 (faster tuning).
/// </summary>
public static class BootstrapV2
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (SceneManager.GetActiveScene().name != "SimulationSceneV2") return;

        Time.fixedDeltaTime = SimConfig.FixedTimestep;
        Physics.gravity = new Vector3(0f, -9.81f, 0f);

        BuildLighting();
        var floorFriction = new PhysicMaterial("FloorDriveFriction")
        {
            dynamicFriction = SimConfigV2.WheelDynamicFriction,
            staticFriction = SimConfigV2.WheelStaticFriction,
            frictionCombine = PhysicMaterialCombine.Average,
            bounceCombine = PhysicMaterialCombine.Minimum,
        };
        CourseBuilder.Build(floorFriction);

        bool use3D = PlayerPrefs.GetInt(Bootstrap.Use3DCameraPrefKey, 0) == 1;
        BuildCameraTopDown2D(!use3D);
        BuildCameraPerspective3D(use3D);

        Vector3 spawnPos = new Vector3(SimConfigV2.Waypoints[0].x, 0.01f, SimConfigV2.Waypoints[0].y);
        var robot = RobotFactoryV2.Create(spawnPos, SimConfig.SpawnRotation);
        var chassisGo = robot.ChassisBody.gameObject;

        var raceTimer = new GameObject("RaceTimer").AddComponent<RaceTimer>();

        var kinematics = chassisGo.AddComponent<KinematicsMonitor>();
        kinematics.cameraHeadTop = robot.CameraHead;

        var planner = chassisGo.AddComponent<TrajectoryPlannerV2>();
        planner.body = robot.ChassisBody;

        var drive = chassisGo.AddComponent<WheelDriveControllerV2>();
        drive.planner = planner;
        drive.wheelLeft = robot.WheelLeft;
        drive.wheelRight = robot.WheelRight;

        chassisGo.AddComponent<RunValidator>();
        chassisGo.AddComponent<TipStabilizerV2>();

        var diag = chassisGo.AddComponent<DiagLoggerV2>();
        diag.chassis = robot.ChassisBody;
        diag.wheelLeft = robot.WheelLeft;
        diag.wheelRight = robot.WheelRight;
        diag.planner = planner;
        diag.drive = drive;

        var logger = new GameObject("DataLogger").AddComponent<DataLogger>();
        logger.kinematics = kinematics;
        logger.raceTimer = raceTimer;
        logger.outputDirName = "SimResultsV2";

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

    static void BuildCameraTopDown2D(bool tagAsMain)
    {
        var camGo = new GameObject("Camera_TopDown2D");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;

        float cx = SimConfig.CourseWidth * 0.5f;
        float cz = SimConfig.CourseHeight * 0.5f;
        camGo.transform.position = new Vector3(cx, 6f, cz);
        camGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        cam.orthographicSize = SimConfig.CourseHeight * 0.5f + 0.3f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 20f;

        if (tagAsMain)
        {
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();
        }
    }

    static void BuildCameraPerspective3D(bool tagAsMain)
    {
        var camGo = new GameObject("Camera_Perspective3D");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = false;
        cam.fieldOfView = 45f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 30f;

        Vector3 target = new Vector3(SimConfig.CourseWidth * 0.5f, 0.3f, SimConfig.CourseHeight * 0.5f);
        camGo.transform.position = new Vector3(target.x, 7.0f, target.z - 0.25f);
        camGo.transform.LookAt(target);

        if (tagAsMain)
        {
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();
        }
    }
}
