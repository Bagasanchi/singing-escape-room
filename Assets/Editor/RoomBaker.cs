using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Experimental.GlobalIllumination;
using Unity.Collections;

// Escape Room > Bake Room Lighting
// Builds every room from RoomCatalog in the editor, merges the props that never move into a few meshes
// (one per colour), bakes the lighting into lightmaps (soft shadows, bounce light, darker corners) and saves
// each room as its own scene: Assets/Scenes/Rooms/Room01.unity and so on. The game then loads those scenes,
// so no light has to cast live shadows and nothing has to be lit from scratch every frame.
//
// Run it again after changing a room's props, colours or lights in code. It takes a few minutes.
// EscapeRoom.unity stays the template: the player, camera and UI come from there.
public static class RoomBaker
{
    const string Template = "Assets/Scenes/EscapeRoom.unity";
    const string Folder = "Assets/Scenes/Rooms";

    [MenuItem("Escape Room/Bake Room Lighting")]
    public static void BakeAll()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Directory.CreateDirectory(Folder);
        SurfaceTextures();
        var settings = LightingSettingsAsset();
        var scenes = new List<EditorBuildSettingsScene>();
        // Light fades with the square of distance, as it does while playing. (Unity's URP normally sets this up,
        // but not when baking from a script, which left the baked rooms dimmer than the live ones.)
        UnityEngine.Experimental.GlobalIllumination.Lightmapping.SetDelegate(RealisticFalloff);
        try {
            for (int i = 0; i < RoomCatalog.Rooms.Length; i++) {
                if (EditorUtility.DisplayCancelableProgressBar("Baking room lighting", RoomCatalog.Rooms[i].Name, (float)i / RoomCatalog.Rooms.Length)) break;
                scenes.Add(new EditorBuildSettingsScene(BakeRoom(i, settings), true));
            }
        } finally {
            EditorUtility.ClearProgressBar();
            UnityEngine.Experimental.GlobalIllumination.Lightmapping.ResetDelegate();
        }
        // Room scenes first (Room01 is where the game starts), then the template as the fallback.
        scenes.Add(new EditorBuildSettingsScene(Template, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        if (!Application.isBatchMode) EditorSceneManager.OpenScene(scenes[0].path);
        Debug.Log("Baked " + (scenes.Count - 1) + " rooms into " + Folder);
    }

    static string BakeRoom(int index, LightingSettings settings)
    {
        var room = RoomCatalog.Rooms[index];
        string name = RoomScenes.Name(index), scenePath = Folder + "/" + name + ".unity", assets = Folder + "/" + name;
        if (AssetDatabase.IsValidFolder(assets)) AssetDatabase.DeleteAsset(assets);
        AssetDatabase.CreateFolder(Folder, name);

        var scene = EditorSceneManager.OpenScene(Template, OpenSceneMode.Single);
        var layout = RoomBuilder.Build(room);

        // Save the materials and the hand-made meshes as assets so the scene can keep them.
        var saved = new HashSet<Object>();
        foreach (var r in Object.FindObjectsByType<MeshRenderer>()) {
            var m = r.sharedMaterial;
            if (m && !AssetDatabase.Contains(m) && saved.Add(m)) AssetDatabase.CreateAsset(m, assets + "/" + Safe(m.name) + ".mat");
        }

        // Things that move (the door, swaying decorations) and the player stay live and are lit by light probes.
        var moving = new List<Transform> { layout.Door.transform };
        foreach (var sway in Object.FindObjectsByType<Sway>()) moving.Add(sway.transform);
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        if (player) moving.Add(player.transform);
        bool Moves(Transform t) { foreach (var m in moving) if (t.IsChildOf(m)) return true; return false; }
        bool IsClue(Transform t) { foreach (var c in layout.Clues) if (t.IsChildOf(c.transform)) return true; return false; }

        // Merge every still, non-clue part into one mesh per material: far fewer objects to draw and to bake.
        // Parts that cast no shadow (the lamp, flames) are merged separately so they still cast none.
        var groups = new Dictionary<(Material, UnityEngine.Rendering.ShadowCastingMode), List<MeshFilter>>();
        int meshCount = 0;
        foreach (var filter in Object.FindObjectsByType<MeshFilter>()) {
            var t = filter.transform;
            var renderer = filter.GetComponent<MeshRenderer>();
            if (!renderer || !filter.sharedMesh) continue;
            if (Moves(t) || IsClue(t)) {
                // Kept as they are: save their hand-made mesh with the scene.
                if (!AssetDatabase.Contains(filter.sharedMesh) && saved.Add(filter.sharedMesh))
                    AssetDatabase.CreateAsset(filter.sharedMesh, assets + "/Part " + (meshCount++) + ".mesh");
                if (IsClue(t)) MakeStatic(filter.gameObject, false);
                continue;
            }
            var key = (renderer.sharedMaterial, renderer.shadowCastingMode);
            if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<MeshFilter>();
            list.Add(filter);
        }
        var merged = new GameObject("Merged props").transform;
        foreach (var group in groups) {
            var parts = new CombineInstance[group.Value.Count];
            for (int i = 0; i < parts.Length; i++) parts[i] = new CombineInstance { mesh = group.Value[i].sharedMesh, transform = group.Value[i].transform.localToWorldMatrix };
            var (material, shadows) = group.Key;
            string label = material.name + (shadows == UnityEngine.Rendering.ShadowCastingMode.Off ? " (no shadow)" : "");
            var mesh = new Mesh { name = label, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(parts, true, true);
            Unwrapping.GenerateSecondaryUVSet(mesh);
            mesh.UploadMeshData(false);
            AssetDatabase.CreateAsset(mesh, assets + "/" + Safe(label) + ".mesh");
            var obj = new GameObject(label);
            obj.transform.SetParent(merged, false);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = obj.AddComponent<MeshRenderer>(); mr.sharedMaterial = material;
            MakeStatic(obj, true);
            mr.shadowCastingMode = shadows;
            // The originals keep their colliders (so you still bump into furniture) but stop drawing.
            foreach (var filter in group.Value) {
                var go = filter.gameObject;
                Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
                Object.DestroyImmediate(filter);
                if (!go.GetComponent<Collider>() && go.transform.childCount == 0 && go.GetComponents<Component>().Length == 1) Object.DestroyImmediate(go);
            }
        }

        // The room lamp is baked, soft shadows included. Flickering candles, lanterns and fires stay live but cast no shadows.
        foreach (var light in Object.FindObjectsByType<Light>()) {
            if (light.GetComponent<Flicker>()) { light.lightmapBakeType = LightmapBakeType.Realtime; light.shadows = LightShadows.None; continue; }
            light.lightmapBakeType = LightmapBakeType.Baked;
            light.shadows = LightShadows.Soft;
            light.shapeRadius = .12f;
            // The live rooms also got light from the sky "leaking" through the walls. Baking blocks that properly,
            // so the lamp is made stronger and its light bounces more, which keeps the rooms as bright as before.
            light.intensity *= 2.6f;
            light.bounceIntensity = 2.2f;
        }

        // Light probes carry the baked light to the door, the swaying decorations and anything else that moves.
        var probes = new List<Vector3>();
        for (float x = -3.6f; x <= 3.61f; x += 1.2f)
            for (float z = -2.7f; z <= 2.71f; z += 1.35f)
                foreach (float y in new[] { .25f, 1.3f, 2.7f }) probes.Add(new Vector3(x, y, z));
        foreach (float z in new[] { 3.1f, 3.8f, 4.8f }) foreach (float y in new[] { .25f, 1.3f, 2.4f }) probes.Add(new Vector3(1.1f, y, z));
        new GameObject("Light probes").AddComponent<LightProbeGroup>().probePositions = probes.ToArray();

        // A baked reflection probe: polished brass and lacquer reflect the room around them, at no cost per frame.
        var probe = new GameObject("Reflection probe").AddComponent<ReflectionProbe>();
        probe.transform.position = new Vector3(0, 1.5f, 0);
        probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Baked;
        probe.size = new Vector3(8.2f, 3.2f, 6.4f); probe.boxProjection = true; probe.resolution = 128;
        probe.hdr = true;

        var marker = new GameObject("Baked room").AddComponent<BakedRoom>();
        marker.roomIndex = index; marker.door = layout.Door; marker.clues = layout.Clues;

        UnityEditor.Lightmapping.lightingSettings = settings;
        EditorSceneManager.SaveScene(scene, scenePath);
        UnityEditor.Lightmapping.Bake();
        // A live reflection probe cost about 3 ms a frame on Intel graphics. Its baked picture of the room is used as
        // the scene's own reflection instead, which every material reads anyway, so the probe can go.
        var cube = probe.bakedTexture;
        if (cube) {
            UnityEngine.RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
            UnityEngine.RenderSettings.customReflectionTexture = cube;
        }
        Object.DestroyImmediate(probe.gameObject);
        EditorSceneManager.SaveScene(scene, scenePath);
        return scenePath;
    }

    static void MakeStatic(GameObject obj, bool batch)
    {
        var flags = StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.OccludeeStatic;
        if (batch) flags |= StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic;
        GameObjectUtility.SetStaticEditorFlags(obj, flags);
        var r = obj.GetComponent<MeshRenderer>();
        if (r) r.receiveGI = ReceiveGI.Lightmaps;
    }

    // Shared bake settings: soft and clean, but quick enough to bake all rooms in a few minutes.
    static LightingSettings LightingSettingsAsset()
    {
        string path = Folder + "/RoomLighting.lighting";
        var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
        if (!s) { s = new LightingSettings { name = "RoomLighting" }; AssetDatabase.CreateAsset(s, path); }
        s.bakedGI = true;
        s.realtimeGI = false;
        s.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
        s.lightmapResolution = 28;
        s.lightmapPadding = 4;
        s.lightmapMaxSize = 1024;
        s.directSampleCount = 32;
        s.indirectSampleCount = 256;
        s.environmentSampleCount = 128;
        s.maxBounces = 3;
        s.ao = true;
        s.aoMaxDistance = .6f;
        s.aoExponentIndirect = 1;
        s.aoExponentDirect = 0;
        s.indirectScale = 1.5f;
        s.directionalityMode = LightmapsMode.NonDirectional;
        s.lightmapCompression = LightmapCompression.NormalQuality;
        s.filteringMode = LightingSettings.FilterMode.Auto;
        EditorUtility.SetDirty(s);
        return s;
    }

    static void RealisticFalloff(Light[] requests, NativeArray<LightDataGI> output)
    {
        var data = new LightDataGI();
        for (int i = 0; i < requests.Length; i++) {
            var light = requests[i];
            switch (light.type) {
                case UnityEngine.LightType.Directional: { var d = new DirectionalLight(); LightmapperUtils.Extract(light, ref d); data.Init(ref d); break; }
                case UnityEngine.LightType.Point: { var p = new PointLight(); LightmapperUtils.Extract(light, ref p); data.Init(ref p); break; }
                case UnityEngine.LightType.Spot: { var s = new SpotLight(); LightmapperUtils.Extract(light, ref s); data.Init(ref s); break; }
                default: data.InitNoBake(light.GetEntityId()); break;
            }
            data.falloff = FalloffType.InverseSquared;
            output[i] = data;
        }
    }

    // Saves the generated surface textures (wood, plaster, fabric...) under Resources/Surfaces as PNGs,
    // with normal maps marked as such, so materials can point at real files.
    static void SurfaceTextures()
    {
        const string dir = "Assets/Resources/Surfaces";
        Directory.CreateDirectory(dir);
        foreach (var name in Surfaces.TextureNames) {
            string path = dir + "/" + name + ".png";
            if (File.Exists(path)) continue;
            var tex = Surfaces.Make(name);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (name.EndsWith("Normal")) importer.textureType = TextureImporterType.NormalMap;
            importer.wrapMode = TextureWrapMode.Repeat; importer.anisoLevel = 4; importer.maxTextureSize = 512;
            importer.SaveAndReimport();
        }
    }

    static string Safe(string s) { foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s; }
}
