using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Input;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// V2 counterpart of VideoRecorderRunner: records the SimulationSceneV2 run to an MP4
/// under SimResultsV2/, using the same Recorder-package technique (CameraInputSettings
/// off the tagged Main Camera, so it also works in -batchmode).
/// </summary>
[InitializeOnLoad]
public static class VideoRecorderRunnerV2
{
    const string ScenePath = "Assets/Scenes/SimulationSceneV2.unity";
    const double TimeoutRealSeconds = 1800;
    const double TailSeconds = 2.0;
    const string ActiveKey = "VideoRecorderRunnerV2_Active";
    const string StartTimeKey = "VideoRecorderRunnerV2_StartRealTime";
    const string DoneTimeKey = "VideoRecorderRunnerV2_DoneRealTime";
    const string OutputNameKey = "VideoRecorderRunnerV2_OutputName";

    static RecorderController controller;
    static bool recordingStarted;

    static VideoRecorderRunnerV2()
    {
        if (SessionState.GetBool(ActiveKey, false))
            EditorApplication.update += Tick;
    }

    [MenuItem("Tools/V2/Record Simulation Video (2D Top-Down)")]
    public static void Run2D()
    {
        PlayerPrefs.SetInt(Bootstrap.Use3DCameraPrefKey, 0);
        PlayerPrefs.Save();
        RunInternal("simulation_video_v2");
    }

    [MenuItem("Tools/V2/Record Simulation Video (3D Perspective)")]
    public static void Run3D()
    {
        PlayerPrefs.SetInt(Bootstrap.Use3DCameraPrefKey, 1);
        PlayerPrefs.Save();
        RunInternal("simulation_video_3d_v2");
    }

    static void RunInternal(string outputFileName)
    {
        SessionState.SetString(OutputNameKey, outputFileName);
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetBool(ActiveKey, true);
        SessionState.SetFloat(StartTimeKey, (float)EditorApplication.timeSinceStartup);
        SessionState.SetFloat(DoneTimeKey, -1f);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static RecorderController BuildController()
    {
        var controllerSettings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
        var movieSettings = ScriptableObject.CreateInstance<MovieRecorderSettings>();
        movieSettings.name = "SimulationRecorderV2";
        movieSettings.Enabled = true;
        movieSettings.OutputFormat = MovieRecorderSettings.VideoRecorderOutputFormat.MP4;
        movieSettings.ImageInputSettings = new CameraInputSettings
        {
            Source = ImageSource.MainCamera,
            OutputWidth = 1280,
            OutputHeight = 720,
        };
        movieSettings.AudioInputSettings.PreserveAudio = false;

        string outDir = Path.Combine(Application.dataPath, "..", "SimResultsV2");
        Directory.CreateDirectory(outDir);
        string outputName = SessionState.GetString(OutputNameKey, "simulation_video_v2");
        movieSettings.OutputFile = Path.Combine(outDir, outputName);

        controllerSettings.AddRecorderSettings(movieSettings);
        controllerSettings.SetRecordModeToManual();
        controllerSettings.FrameRate = 30f;
        controllerSettings.CapFrameRate = true;
        return new RecorderController(controllerSettings);
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;

        if (!recordingStarted)
        {
            controller = BuildController();
            controller.PrepareRecording();
            controller.StartRecording();
            recordingStarted = true;
            Debug.Log("[VideoRecorderRunnerV2] Recording started.");
        }

        var timer = Object.FindObjectOfType<RaceTimer>();
        if (timer == null) return;

        double now = EditorApplication.timeSinceStartup;
        double start = SessionState.GetFloat(StartTimeKey, (float)now);
        float doneAt = SessionState.GetFloat(DoneTimeKey, -1f);

        bool justFinished = (timer.HasFinished || timer.Invalidated) && doneAt < 0f;
        if (justFinished)
        {
            SessionState.SetFloat(DoneTimeKey, (float)now);
            doneAt = (float)now;
        }

        bool tailElapsed = doneAt >= 0f && (now - doneAt) > TailSeconds;
        bool timedOut = (now - start) > TimeoutRealSeconds;

        if (Time.frameCount % 60 == 0)
            Debug.Log($"[VideoRecorderRunnerV2] tick now={now:F2} start={start:F2} doneAt={doneAt:F2} tailElapsed={tailElapsed} timedOut={timedOut} simTime={Time.time:F2}");

        if (tailElapsed || timedOut)
        {
            Debug.Log($"[VideoRecorderRunnerV2] RESULT finished={timer.HasFinished} invalid={timer.Invalidated} elapsed={timer.ElapsedTime:F3}");
            controller.StopRecording();
            EditorApplication.update -= Tick;
            SessionState.SetBool(ActiveKey, false);
            EditorApplication.isPlaying = false;
            EditorApplication.Exit(0);
        }
    }
}
