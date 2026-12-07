using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class EntityPortraitGenerator
{
    private const int Size = 512;
    private const float FocusHeight = 1f;
    private const int CropPadding = 4;
    private const float Padding = 1.05f;
    private const string OutputFolder = "Assets/Visuals/Portraits";
    private const string CharacterPrefabsFolder = "Assets/Prefabs/Characters";

    [MenuItem("Tools/Generate Missing Entity Portraits")]
    public static void GenerateMissing() => GenerateAll(onlyMissing: true);

    [MenuItem("Tools/Regenerate All Entity Portraits")]
    private static void RegenerateAll() => GenerateAll(onlyMissing: false);

    private static string NormalizeName(string raw) =>
        string.IsNullOrEmpty(raw)
            ? raw
            : string.Concat(raw.Split(new[] { ' ', '_', '-' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(part => char.ToUpperInvariant(part[0]) + part.Substring(1)));

    private static void GenerateAll(bool onlyMissing)
    {
        var generated = false;
        var coveredNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var guid in AssetDatabase.FindAssets("t:EntityAssets"))
        {
            var assets = AssetDatabase.LoadAssetAtPath<EntityAssets>(AssetDatabase.GUIDToAssetPath(guid));
            if (assets == null || assets.Model3D == null) continue;
            var name = NormalizeName(assets.Id);
            coveredNames.Add(name);
            if (onlyMissing && assets.Model2D != null) continue;
            var sprite = GenerateFor(name, assets.Model3D);
            if (sprite == null) continue;
            assets.Model2D = sprite;
            EditorUtility.SetDirty(assets);
            generated = true;
        }

        if (AssetDatabase.IsValidFolder(CharacterPrefabsFolder))
        {
            var prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { CharacterPrefabsFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(p => Path.GetDirectoryName(p.Substring(CharacterPrefabsFolder.Length + 1)) is { Length: > 0 } ? 1 : 0)
                .ThenBy(p => p.Count(c => c == '/'))
                .ThenBy(p => p, StringComparer.OrdinalIgnoreCase);

            foreach (var path in prefabs)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;
                var name = NormalizeName(prefab.name);
                if (!coveredNames.Add(name)) continue;
                if (onlyMissing && File.Exists($"{OutputFolder}/{name}_Portrait.png")) continue;
                if (GenerateFor(name, prefab) != null) generated = true;
            }
        }

        if (generated) AssetDatabase.SaveAssets();
    }

    private static Sprite GenerateFor(string id, GameObject modelPrefab)
    {
        if (modelPrefab == null)
        {
            Debug.LogWarning($"[Portrait] {id} has no Model3D");
            return null;
        }

        var stage = new GameObject("PortraitStage") { hideFlags = HideFlags.HideAndDontSave };
        stage.transform.position = new Vector3(0f, 10000f, 0f);

        var model = Object.Instantiate(modelPrefab, stage.transform);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        PoseFirstFrame(model);

        if (!TryGetBounds(model, out var bounds))
        {
            Debug.LogWarning($"[Portrait] {id} model has no renderers");
            Object.DestroyImmediate(stage);
            return null;
        }

        var camera = BuildCamera(stage.transform, bounds);
        var capture = Capture(camera);
        Object.DestroyImmediate(stage);

        var texture = CropToContent(capture);
        if (texture != capture) Object.DestroyImmediate(capture);

        Directory.CreateDirectory(OutputFolder);
        var path = $"{OutputFolder}/{id}_Portrait.png";
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);

        AssetDatabase.Refresh();
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        Debug.Log($"[Portrait] {id} -> {path}");
        return sprite;
    }

    private static Texture2D CropToContent(Texture2D source)
    {
        var pixels = source.GetPixels32();
        int minX = source.width, minY = source.height, maxX = -1, maxY = -1;

        for (var y = 0; y < source.height; y++)
        for (var x = 0; x < source.width; x++)
        {
            if (pixels[y * source.width + x].a == 0) continue;
            if (x < minX) minX = x;
            if (x > maxX) maxX = x;
            if (y < minY) minY = y;
            if (y > maxY) maxY = y;
        }

        if (maxX < 0) return source;

        minX = Mathf.Max(0, minX - CropPadding);
        minY = Mathf.Max(0, minY - CropPadding);
        maxX = Mathf.Min(source.width - 1, maxX + CropPadding);
        maxY = Mathf.Min(source.height - 1, maxY + CropPadding);

        var width = maxX - minX + 1;
        var height = maxY - minY + 1;
        if (width == source.width && height == source.height) return source;

        var cropped = new Texture2D(width, height, TextureFormat.RGBA32, false);
        cropped.SetPixels(source.GetPixels(minX, minY, width, height), 0);
        cropped.Apply();
        return cropped;
    }

    private static void PoseFirstFrame(GameObject model)
    {
        foreach (var skinned in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            skinned.updateWhenOffscreen = true;

        var animator = model.GetComponentInChildren<Animator>();
        if (animator == null) return;

        var clip = DefaultClip(animator.runtimeAnimatorController);
        if (clip == null) return;

        clip.SampleAnimation(animator.gameObject, 0f);
    }

    private static AnimationClip DefaultClip(RuntimeAnimatorController controller)
    {
        if (controller == null) return null;

        var overrides = controller as AnimatorOverrideController;
        if ((overrides != null ? overrides.runtimeAnimatorController : controller) is AnimatorController editable)
            foreach (var layer in editable.layers)
                if (layer.stateMachine != null && layer.stateMachine.defaultState != null
                    && layer.stateMachine.defaultState.motion is AnimationClip stateClip)
                    return overrides != null && overrides[stateClip] != null ? overrides[stateClip] : stateClip;

        var clips = controller.animationClips;
        return clips != null && clips.Length > 0 ? clips[0] : null;
    }

    private static bool TryGetBounds(GameObject model, out Bounds bounds)
    {
        var renderers = model.GetComponentsInChildren<Renderer>();
        bounds = default;
        if (renderers.Length == 0) return false;
        bounds = renderers[0].bounds;
        for (var i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return true;
    }

    private static Camera BuildCamera(Transform stage, Bounds bounds)
    {
        var cameraObject = new GameObject("PortraitCamera");
        cameraObject.transform.SetParent(stage);

        var camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.clear;
        camera.orthographic = true;
        var halfHeight = bounds.extents.y * FocusHeight;
        var focus = new Vector3(bounds.center.x, bounds.max.y - halfHeight, bounds.center.z);

        camera.orthographicSize = Mathf.Max(halfHeight, bounds.extents.x) * Padding;
        camera.nearClipPlane = 0.01f;
        camera.farClipPlane = bounds.size.magnitude * 4f + 10f;
        camera.transform.position = focus + Vector3.forward * (bounds.extents.magnitude * 2f + 1f);
        camera.transform.LookAt(focus);
        camera.enabled = false;

        var lightObject = new GameObject("PortraitLight");
        lightObject.transform.SetParent(cameraObject.transform);
        lightObject.transform.localPosition = Vector3.zero;
        lightObject.transform.localRotation = Quaternion.Euler(25f, -20f, 0f);
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.3f;

        return camera;
    }

    private static Texture2D Capture(Camera camera)
    {
        var target = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32);
        camera.targetTexture = target;

        if (GraphicsSettings.currentRenderPipeline != null)
            camera.SubmitRenderRequest(new RenderPipeline.StandardRequest { destination = target });
        else
            camera.Render();

        var previous = RenderTexture.active;
        RenderTexture.active = target;
        var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        texture.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
        texture.Apply();
        RenderTexture.active = previous;

        camera.targetTexture = null;
        RenderTexture.ReleaseTemporary(target);
        return texture;
    }
}
