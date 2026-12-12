using System.Collections;
using System.IO;
using System.Reflection;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

// Automatic speed test. Does nothing in normal play: it only runs when the game is started with -perfbench.
// It visits every room, turns the player slowly through a full circle, and records Unity Profiler counters
// (frame time, main/render thread, GPU, batches, draw calls, triangles, shadow casters, garbage) per room.
// It then shows the singing sheet music for a few seconds and measures that too, writes results.csv,
// saves a .raw Profiler capture per room (open them in Window > Analysis > Profiler > Load), and quits.
public sealed class PerfBenchmark : MonoBehaviour
{
    const float Warmup = 2f, Measure = 6f, Capture = 2f;
    string outDir;
    readonly StringBuilder csv = new StringBuilder();
    float yaw;
    bool spinning;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var args = System.Environment.GetCommandLineArgs();
        if (System.Array.IndexOf(args, "-perfbench") < 0) return;
        var go = new GameObject("Perf benchmark");
        DontDestroyOnLoad(go);
        var bench = go.AddComponent<PerfBenchmark>();
        int i = System.Array.IndexOf(args, "-perfout");
        bench.outDir = i >= 0 && i + 1 < args.Length ? args[i + 1] : Path.Combine(Application.persistentDataPath, "perf");
        Directory.CreateDirectory(bench.outDir);
    }

    // -ab name,name   switches render features off for A/B tests, so their cost can be measured without rebuilding.
    // -rooms N        only test the first N rooms.
    string[] ab = new string[0];
    int roomCount = int.MaxValue;
    static string Arg(string name)
    {
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }
    bool Off(string feature) => System.Array.IndexOf(ab, feature) >= 0;

    void ApplyAB()
    {
        if (ab.Length == 0) return;
        var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
        if (urp) {
            if (Off("hdr")) urp.supportsHDR = false;
            if (Off("opaque")) urp.supportsCameraOpaqueTexture = false;
            if (Off("depth")) urp.supportsCameraDepthTexture = false;
            if (Off("scale")) urp.renderScale = .75f;
            foreach (var data in urp.rendererDataList)
                foreach (var feature in data.rendererFeatures)
                    if (feature.GetType().Name.Contains("Occlusion")) {
                        if (Off("ssao")) feature.SetActive(false);
                        if (Off("ssaocheap")) CheapSsao(feature);
                    }
        }
        foreach (var cam in FindObjectsByType<Camera>()) {
            var extra = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (!extra) continue;
            if (Off("post")) extra.renderPostProcessing = false;
            if (Off("shadows")) extra.renderShadows = false;
        }
        var mats = new System.Collections.Generic.HashSet<Material>();
        foreach (var r in FindObjectsByType<Renderer>()) foreach (var m in r.sharedMaterials) if (m) mats.Add(m);
        foreach (var m in mats) {
            if (Off("normal")) m.DisableKeyword("_NORMALMAP");
            if (Off("tex")) m.SetTexture("_BaseMap", null);
            if (Off("glow")) m.DisableKeyword("_EMISSION");
            if (Off("aniso")) foreach (var id in m.GetTexturePropertyNameIDs()) { var t = m.GetTexture(id); if (t) t.anisoLevel = 0; }
        }
        if (Off("probe")) foreach (var p in FindObjectsByType<ReflectionProbe>()) p.enabled = false;
        foreach (var light in FindObjectsByType<Light>()) {
            if (light.type == LightType.Directional && Off("sun")) light.enabled = false;
            if (light.type == LightType.Directional && Off("sunshadow")) light.shadows = LightShadows.None;
            if (Off("softshadow") && light.shadows == LightShadows.Soft) light.shadows = LightShadows.Hard;
        }
    }

    // Half resolution, depth only (no extra normals pass), 4 samples, fast blur.
    static void CheapSsao(UnityEngine.Rendering.Universal.ScriptableRendererFeature feature)
    {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
        var settings = feature.GetType().GetField("m_Settings", flags).GetValue(feature);
        var t = settings.GetType();
        void Set(string name, object v) { var f = t.GetField(name, flags); if (f != null) f.SetValue(settings, f.FieldType.IsEnum ? System.Enum.ToObject(f.FieldType, v) : v); }
        Set("Downsample", true); Set("AfterOpaque", true); Set("Source", 0); Set("NormalSamples", 2); Set("Samples", 2); Set("BlurQuality", 2);
        feature.Create();
    }

    IEnumerator Start()
    {
        QualitySettings.vSyncCount = 0;
        Application.runInBackground = true;
        Application.targetFrameRate = -1;
        ab = (Arg("-ab") ?? "").Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries);
        if (int.TryParse(Arg("-rooms"), out int n)) roomCount = n;
        csv.AppendLine("room,frames,avg_ms,p95_ms,max_ms,fps,cpu_main_ms,cpu_render_ms,gpu_ms,batches,setpass,drawcalls,tris,verts,shadow_casters,gc_kb_frame,gameobjects,renderers,lights,materials");
        File.WriteAllText(Path.Combine(outDir, "system.txt"),
            SystemInfo.graphicsDeviceName + "\n" + SystemInfo.graphicsDeviceType + "\n" + SystemInfo.processorType + "\n"
            + Screen.width + "x" + Screen.height + "\n" + QualitySettings.names[QualitySettings.GetQualityLevel()] + "\n");

        for (int room = 0; room < Mathf.Min(roomCount, RoomCatalog.Rooms.Length); room++) {
            GameSession.Room = room; GameSession.ShowTitle = false;
            yield return RoomScenes.LoadAsync(room);
            yield return Run(RoomCatalog.Rooms[room].Name, room, false);
        }
        // The singing screen, in the first room.
        GameSession.Room = 0; GameSession.ShowTitle = false;
        yield return RoomScenes.LoadAsync(0);
        yield return Run("Singing overlay (" + RoomCatalog.Rooms[0].Name + ")", 99, true);

        File.WriteAllText(Path.Combine(outDir, "results.csv"), csv.ToString());
        Application.Quit();
    }

    IEnumerator Run(string label, int id, bool singing)
    {
        yield return null;
        ApplyAB();
        var player = FindAnyObjectByType<FirstPersonPlayer>();
        if (singing) StartFakeSong(player);
        player.transform.position = new Vector3(0, player.transform.position.y, -.5f);
        // One still picture per room, looking at the table and the doorway, for before/after comparisons.
        spinning = false;
        player.transform.rotation = Quaternion.Euler(0, 20, 0);
        yield return new WaitForSecondsRealtime(Warmup + 2.5f);
        ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "shot" + id.ToString("00") + ".png"));
        yield return null;
        player.transform.rotation = Quaternion.Euler(0, 200, 0);
        yield return new WaitForSecondsRealtime(.3f);
        ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "shot" + id.ToString("00") + "b.png"));
        yield return null;
        // Close-ups of the table clue and the side-table clue, looking down a little.
        var pitch = typeof(FirstPersonPlayer).GetField("cameraPitch", BindingFlags.NonPublic | BindingFlags.Instance);
        var controller = player.GetComponent<CharacterController>();
        foreach (var (spot, yawAt, down, tag) in new[] { (new Vector3(1.5f, 0, -.6f), -50f, 32f, "c"), (new Vector3(1.6f, 0, -1.1f), 135f, 30f, "d") }) {
            if (controller) controller.enabled = false;
            player.transform.position = new Vector3(spot.x, player.transform.position.y, spot.z);
            if (controller) controller.enabled = true;
            player.transform.rotation = Quaternion.Euler(0, yawAt, 0);
            pitch?.SetValue(player, down);
            yield return new WaitForSecondsRealtime(.4f);
            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "shot" + id.ToString("00") + tag + ".png"));
            yield return null;
        }
        pitch?.SetValue(player, 0f);
        if (controller) controller.enabled = false;
        player.transform.position = new Vector3(0, player.transform.position.y, -.5f);
        if (controller) controller.enabled = true;
        yaw = 0; spinning = true;
        yield return new WaitForSecondsRealtime(.5f);

        using var mainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 1024);
        using var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count", 1024);
        using var setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count", 1024);
        using var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count", 1024);
        using var tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count", 1024);
        using var verts = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Vertices Count", 1024);
        using var casters = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count", 1024);
        using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1024);

        var times = new System.Collections.Generic.List<float>();
        double cpuMain = 0, cpuRender = 0, gpu = 0; int timed = 0;
        var timings = new FrameTiming[1];
        float end = Time.realtimeSinceStartup + Measure;
        while (Time.realtimeSinceStartup < end) {
            yield return null;
            times.Add(Time.unscaledDeltaTime * 1000);
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, timings) > 0) {
                cpuMain += timings[0].cpuMainThreadFrameTime; cpuRender += timings[0].cpuRenderThreadFrameTime; gpu += timings[0].gpuFrameTime; timed++;
            }
        }
        times.Sort();
        float avg = 0; foreach (var t in times) avg += t; avg /= times.Count;
        float p95 = times[Mathf.Min(times.Count - 1, (int)(times.Count * .95f))], max = times[times.Count - 1];
        int materials = 0;
        var renderers = FindObjectsByType<Renderer>(FindObjectsInactive.Exclude);
        var unique = new System.Collections.Generic.HashSet<Material>();
        foreach (var r in renderers) foreach (var m in r.sharedMaterials) if (m) unique.Add(m);
        materials = unique.Count;
        int objects = FindObjectsByType<Transform>(FindObjectsInactive.Exclude).Length;
        int lights = FindObjectsByType<Light>(FindObjectsInactive.Exclude).Length;
        csv.AppendLine(string.Join(",", Quote(label), times.Count, F(avg), F(p95), F(max), F(1000 / avg),
            F(timed > 0 ? cpuMain / timed : -1), F(timed > 0 ? cpuRender / timed : -1), F(timed > 0 ? gpu / timed : -1),
            Avg(batches), Avg(setPass), Avg(draws), Avg(tris), Avg(verts), Avg(casters), F(Avg(gc) / 1024f),
            objects, renderers.Length, lights, materials));
        File.WriteAllText(Path.Combine(outDir, "results.csv"), csv.ToString());

        // A short Profiler capture of this room, for opening in the Profiler window. Skipped in A/B tests.
        spinning = false;
        if (ab.Length > 0 || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-noraw") >= 0) yield break;
        spinning = true;
        Profiler.logFile = Path.Combine(outDir, "room" + id.ToString("00"));
        Profiler.enableBinaryLog = true; Profiler.enabled = true;
        yield return new WaitForSecondsRealtime(Capture);
        Profiler.enabled = false; Profiler.enableBinaryLog = false; Profiler.logFile = "";
        spinning = false;
    }

    // Turn the player a full circle every 6 seconds so every wall and prop gets drawn.
    void LateUpdate()
    {
        if (!spinning) return;
        var player = FindAnyObjectByType<FirstPersonPlayer>();
        if (!player) return;
        yaw += Time.unscaledDeltaTime * 60;
        player.transform.rotation = Quaternion.Euler(0, yaw, 0);
    }

    // Puts MusicRoom into its singing state without a microphone, so only the sheet-music drawing is added.
    static void StartFakeSong(FirstPersonPlayer player)
    {
        var room = player.GetComponent<MusicRoom>();
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var type = typeof(MusicRoom);
        var tune = (SongData)type.GetField("tune", flags).GetValue(room);
        type.GetField("song", flags).SetValue(room, new SingingLock(tune, false));
        var phase = type.GetField("phase", flags);
        phase.SetValue(room, System.Enum.Parse(phase.FieldType, "Paused"));
    }

    static long Avg(ProfilerRecorder r)
    {
        int n = r.Count; if (n == 0) return -1;
        long sum = 0; for (int i = 0; i < n; i++) sum += r.GetSample(i).Value;
        return sum / n;
    }
    static string F(double v) => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
    static string Quote(string s) => "\"" + s.Replace("\"", "'") + "\"";
}
