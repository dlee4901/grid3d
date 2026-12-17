using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class VfxBuilder
{
    private const string VfxFolder = "Assets/Visuals/VFX";
    private const string MaterialFolder = "Assets/Visuals/VFX/Materials";
    private const string PrefabFolder = "Assets/Prefabs/VFX";
    private const string ShaderName = "Grid3D/StylizedVfx";
    private const float DefaultDuration = 1f;

    private readonly struct VfxPalette
    {
        public Color Core { get; }
        public Color Mid { get; }
        public Color Edge { get; }
        public float Intensity { get; }
        public bool Solid { get; }
        public float Alpha { get; }

        public VfxPalette(Color core, Color mid, Color edge, float intensity = 2.4f, bool solid = false, float alpha = 0.92f)
        {
            Core = core;
            Mid = mid;
            Edge = edge;
            Intensity = intensity;
            Solid = solid;
            Alpha = alpha;
        }
    }

    private sealed class VfxSpec
    {
        public string RawName;
        public string Key;
        public string PascalName;
        public string ModelPath;
        public string Subfolder;
        public bool Loop;
    }

    private static readonly Dictionary<string, string> TerrainVfxToId = new(StringComparer.OrdinalIgnoreCase)
    {
        { "burning", "Burning" },
        { "thorns", "Thorns" },
        { "ice", "Freezing" },
        { "wet", "Wet" }
    };

    private static readonly Dictionary<string, string> AbilityVfxAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        { "bombexplode", "explode" },
        { "bombticking", "ticking" },
        { "slimeclone", "clone" },
        { "slimeslam", "slam" },
        { "stoneunmovable", "unmovable" }
    };

    private static readonly VfxPalette FirePalette = new(
        new Color(1.00f, 0.96f, 0.65f, 1f),
        new Color(1.00f, 0.45f, 0.06f, 1f),
        new Color(0.85f, 0.10f, 0.04f, 1f),
        2.6f);

    private static readonly VfxPalette SteelCyanPalette = new(
        new Color(0.95f, 1.00f, 1.00f, 1f),
        new Color(0.18f, 0.80f, 1.00f, 1f),
        new Color(0.08f, 0.25f, 0.92f, 1f),
        2.6f);

    private static readonly VfxPalette CrimsonPalette = new(
        new Color(1.00f, 0.90f, 0.82f, 1f),
        new Color(1.00f, 0.20f, 0.24f, 1f),
        new Color(0.58f, 0.04f, 0.14f, 1f),
        2.5f);

    private static readonly VfxPalette HolyGoldPalette = new(
        new Color(1.00f, 0.99f, 0.85f, 1f),
        new Color(1.00f, 0.82f, 0.22f, 1f),
        new Color(0.92f, 0.46f, 0.06f, 1f),
        2.6f);

    private static readonly VfxPalette IcePalette = new(
        new Color(0.94f, 0.99f, 1.00f, 1f),
        new Color(0.40f, 0.88f, 1.00f, 1f),
        new Color(0.14f, 0.45f, 0.95f, 1f),
        2.2f);

    private static readonly VfxPalette WaterPalette = new(
        new Color(0.88f, 1.00f, 1.00f, 1f),
        new Color(0.15f, 0.75f, 0.98f, 1f),
        new Color(0.06f, 0.30f, 0.82f, 1f),
        2.2f);

    private static readonly VfxPalette LightningPalette = new(
        new Color(1.00f, 1.00f, 0.85f, 1f),
        new Color(0.45f, 0.88f, 1.00f, 1f),
        new Color(0.48f, 0.24f, 1.00f, 1f),
        2.9f);

    private static readonly VfxPalette WindPalette = new(
        new Color(0.94f, 1.00f, 0.96f, 1f),
        new Color(0.45f, 0.95f, 0.82f, 1f),
        new Color(0.18f, 0.65f, 0.78f, 1f),
        2.2f);

    private static readonly VfxPalette NaturePalette = new(
        new Color(0.75f, 1.00f, 0.42f, 1f),
        new Color(0.24f, 0.82f, 0.24f, 1f),
        new Color(0.08f, 0.36f, 0.12f, 1f),
        1.8f,
        solid: true,
        alpha: 1f);

    private static readonly VfxPalette SlimePalette = new(
        new Color(0.80f, 1.00f, 0.45f, 1f),
        new Color(0.32f, 0.92f, 0.26f, 1f),
        new Color(0.10f, 0.52f, 0.18f, 1f),
        2.1f);

    private static readonly VfxPalette EarthPalette = new(
        new Color(0.92f, 0.78f, 0.56f, 1f),
        new Color(0.58f, 0.42f, 0.28f, 1f),
        new Color(0.26f, 0.18f, 0.14f, 1f),
        1.4f,
        solid: true,
        alpha: 1f);

    private static readonly VfxPalette ShadowPurplePalette = new(
        new Color(0.96f, 0.78f, 1.00f, 1f),
        new Color(0.76f, 0.22f, 0.98f, 1f),
        new Color(0.32f, 0.06f, 0.68f, 1f),
        2.5f);

    private static readonly VfxPalette NecroPalette = new(
        new Color(0.65f, 1.00f, 0.88f, 1f),
        new Color(0.22f, 0.92f, 0.74f, 1f),
        new Color(0.48f, 0.16f, 0.94f, 1f),
        2.5f);

    [MenuItem("Tools/Build All Visuals")]
    public static void BuildAll()
    {
        CharacterModelBuilder.Build();
        Build();
        ContentVisualsSync.Sync(generateMissingPortraits: false);
        EntityPortraitGenerator.RegenerateAll();
    }

    [MenuItem("Tools/Build VFX")]
    public static void Build()
    {
        var shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            Debug.LogError($"[VFX] shader '{ShaderName}' not found");
            return;
        }

        EnsureFolder(MaterialFolder);
        var specs = DiscoverVfx().ToArray();
        var builtByKey = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
        var builtByRaw = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
        var count = 0;
        foreach (var spec in specs)
        {
            ConfigureVfxImport(spec.ModelPath, spec.Loop);
            var clip = FindClip(spec.ModelPath);
            var controller = BuildController(spec, clip);
            var prefab = BuildPrefab(spec, controller, clip, shader);
            if (prefab == null) continue;
            count++;
            builtByRaw[spec.RawName] = prefab;
            builtByKey[spec.Key] = prefab;
            if (AbilityVfxAliases.TryGetValue(spec.Key, out var alias))
                builtByKey[alias] = prefab;
        }

        var terrainLinked = LinkTerrainVfx(builtByRaw);
        var abilitiesLinked = LinkAbilityVfx(builtByKey);
        AssetDatabase.SaveAssets();
        Debug.Log($"[VFX] built {count} VFX prefabs in {PrefabFolder}; linked {terrainLinked} terrain and {abilitiesLinked} ability visuals");
    }

    private static IEnumerable<VfxSpec> DiscoverVfx()
    {
        if (!AssetDatabase.IsValidFolder(VfxFolder)) yield break;
        var candidates = new List<VfxSpec>();
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { VfxFolder }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) continue;
            var relative = path.Substring(VfxFolder.Length + 1);
            var dir = Path.GetDirectoryName(relative)?.Replace('\\', '/');
            var rawName = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            var subfolder = TopSubfolder(dir, rawName);
            candidates.Add(new VfxSpec
            {
                RawName = rawName,
                Key = EntityModel.NormalizeAbilityKey(rawName),
                PascalName = ToPascalCase(rawName),
                ModelPath = path,
                Subfolder = subfolder,
                Loop = TerrainVfxToId.ContainsKey(rawName)
            });
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var spec in candidates
            .OrderBy(s => string.IsNullOrEmpty(s.Subfolder) ? 0 : 1)
            .ThenBy(s => s.Subfolder, StringComparer.OrdinalIgnoreCase)
            .ThenBy(s => s.RawName, StringComparer.OrdinalIgnoreCase))
        {
            if (seen.Add(spec.RawName)) yield return spec;
        }
    }

    private static string TopSubfolder(string dir, string rawName)
    {
        if (string.IsNullOrEmpty(dir)) return null;
        var segments = dir.Split('/');
        if (segments.Length == 1 && segments[0].Equals(rawName, StringComparison.OrdinalIgnoreCase)) return null;
        return segments[0];
    }

    private static void ConfigureVfxImport(string path, bool loop)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) return;
        var changed = false;
        if (!importer.preserveHierarchy)
        {
            importer.preserveHierarchy = true;
            changed = true;
        }
        var hadExplicit = importer.clipAnimations.Length > 0;
        var clips = hadExplicit ? importer.clipAnimations : importer.defaultClipAnimations;
        if (!hadExplicit && clips.Length > 0) changed = true;
        foreach (var clip in clips)
        {
            if (clip.loopTime == loop) continue;
            clip.loopTime = loop;
            changed = true;
        }
        if (!changed) return;
        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }

    private static AnimationClip FindClip(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal))
            .FirstOrDefault();
    }

    private static AnimatorController BuildController(VfxSpec spec, AnimationClip clip)
    {
        var folder = string.IsNullOrEmpty(spec.Subfolder)
            ? $"{VfxFolder}/Controllers"
            : $"{VfxFolder}/{spec.Subfolder}/Controllers";
        EnsureFolder(folder);
        var path = $"{folder}/{spec.PascalName}.controller";
        AssetDatabase.DeleteAsset(path);
        var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        var machine = controller.layers[0].stateMachine;
        var play = machine.AddState("Play", new Vector3(300f, 0f));
        play.motion = clip;
        machine.defaultState = play;
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static GameObject BuildPrefab(VfxSpec spec, RuntimeAnimatorController controller, AnimationClip clip, Shader shader)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(spec.ModelPath);
        if (model == null)
        {
            Debug.LogError($"[VFX] model not found: {spec.ModelPath}");
            return null;
        }
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
        instance.name = spec.PascalName;
        ApplyStylizedMaterials(instance, spec, shader);

        if (!instance.TryGetComponent(out Animator animator)) animator = instance.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        if (!instance.TryGetComponent(out VfxInstance vfx)) vfx = instance.AddComponent<VfxInstance>();
        var serialized = new SerializedObject(vfx);
        var duration = clip != null && clip.length > 0f ? clip.length : DefaultDuration;
        serialized.FindProperty("_duration").floatValue = duration;
        serialized.FindProperty("_loop").boolValue = spec.Loop;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        var folder = string.IsNullOrEmpty(spec.Subfolder) ? PrefabFolder : $"{PrefabFolder}/{spec.Subfolder}";
        EnsureFolder(folder);
        var prefab = PrefabUtility.SaveAsPrefabAsset(instance, $"{folder}/{spec.PascalName}.prefab");
        Object.DestroyImmediate(instance);
        return prefab;
    }

    private static void ApplyStylizedMaterials(GameObject root, VfxSpec spec, Shader shader)
    {
        var palette = PaletteFor(spec.Key);
        var maskTexture = FindCompanionTexture(spec.ModelPath);
        var baseMaterial = GetOrCreateMaterial(spec.PascalName, palette, maskTexture, shader, sparkAccent: false);
        var accentMaterial = GetOrCreateMaterial($"{spec.PascalName}_Accent", palette, null, shader, sparkAccent: true);

        foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var useAccent = IsAccentObject(renderer.gameObject.name);
            var target = useAccent ? accentMaterial : baseMaterial;
            var slots = renderer.sharedMaterials;
            for (var i = 0; i < slots.Length; i++) slots[i] = target;
            renderer.sharedMaterials = slots;
        }
    }

    private static bool IsAccentObject(string name)
    {
        if (string.IsNullOrEmpty(name)) return false;
        return name.IndexOf("spark", StringComparison.OrdinalIgnoreCase) >= 0
               || name.IndexOf("flare", StringComparison.OrdinalIgnoreCase) >= 0
               || name.IndexOf("core", StringComparison.OrdinalIgnoreCase) >= 0
               || name.IndexOf("glint", StringComparison.OrdinalIgnoreCase) >= 0
               || name.IndexOf("muzzle", StringComparison.OrdinalIgnoreCase) >= 0
               || name.IndexOf("hit", StringComparison.OrdinalIgnoreCase) >= 0
               || name.IndexOf("tip", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static Texture2D FindCompanionTexture(string modelPath)
    {
        var dir = Path.GetDirectoryName(modelPath)?.Replace('\\', '/');
        if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return null;
        var pngs = Directory.GetFiles(dir, "*.png").OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToArray();
        if (pngs.Length == 0) return null;
        var preferred = pngs.FirstOrDefault(p => p.IndexOf("noise", StringComparison.OrdinalIgnoreCase) >= 0
                                                 || p.IndexOf("streak", StringComparison.OrdinalIgnoreCase) >= 0)
                        ?? pngs[0];
        return AssetDatabase.LoadAssetAtPath<Texture2D>(preferred.Replace('\\', '/'));
    }

    private static Material GetOrCreateMaterial(string name, VfxPalette palette, Texture2D mask, Shader shader, bool sparkAccent)
    {
        var path = $"{MaterialFolder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        else if (material.shader != shader)
        {
            material.shader = shader;
        }

        var boost = sparkAccent ? palette.Intensity * 1.35f : palette.Intensity;
        var solid = palette.Solid && !sparkAccent;
        material.SetColor("_CoreColor", ScaleHdr(palette.Core, boost));
        material.SetColor("_MidColor", ScaleHdr(sparkAccent ? palette.Core : palette.Mid, boost * 0.85f));
        material.SetColor("_EdgeColor", ScaleHdr(palette.Edge, boost * 0.7f));
        material.SetTexture("_MaskTex", mask);
        material.SetFloat("_UseMask", mask != null ? 1f : 0f);
        material.SetVector("_ScrollSpeed", solid ? Vector4.zero : new Vector4(0f, 1.4f, 0f, 0f));
        material.SetFloat("_Alpha", solid ? 1f : palette.Alpha);
        material.SetFloat("_FresnelPower", solid ? 2.4f : 1.8f);
        material.SetFloat("_DepthShade", solid ? 0.75f : 0.45f);
        material.SetFloat("_SrcBlend", (float)(solid ? BlendMode.One : BlendMode.SrcAlpha));
        material.SetFloat("_DstBlend", (float)(solid ? BlendMode.Zero : BlendMode.OneMinusSrcAlpha));
        material.SetFloat("_ZWrite", solid ? 1f : 0f);
        material.renderQueue = solid ? (int)RenderQueue.Geometry : (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Color ScaleHdr(Color color, float intensity)
        => new(color.r * intensity, color.g * intensity, color.b * intensity, 1f);

    private static VfxPalette PaletteFor(string key)
    {
        if (MatchesAny(key, "fire", "burn", "incinerate", "blaze", "hellfire", "bomb", "explode", "ticking"))
            return FirePalette;
        if (MatchesAny(key, "ice", "frost", "freeze", "blizzard"))
            return IcePalette;
        if (MatchesAny(key, "water", "tidal", "tide", "bubble", "wet"))
            return WaterPalette;
        if (MatchesAny(key, "lightning", "arc", "static"))
            return LightningPalette;
        if (MatchesAny(key, "dashcut", "whirlwind", "flowingblade"))
            return SteelCyanPalette;
        if (MatchesAny(key, "wind", "displace", "meditate", "deflect", "piercing", "multishot", "reposition"))
            return WindPalette;
        if (MatchesAny(key, "thorn", "entangle", "growth", "barkskin"))
            return NaturePalette;
        if (MatchesAny(key, "slime"))
            return SlimePalette;
        if (MatchesAny(key, "stone", "boulder", "grounded", "unmovable", "armored", "unstoppable"))
            return EarthPalette;
        if (MatchesAny(key, "skeleton", "soul", "undead"))
            return NecroPalette;
        if (MatchesAny(key, "mind", "mark", "bola", "adaptable"))
            return ShadowPurplePalette;
        if (MatchesAny(key, "stab", "backstab", "blood", "enrage", "chop", "axe", "skewer", "exposing"))
            return CrimsonPalette;
        if (MatchesAny(key, "smite", "divine", "bless", "purify", "sanctuary", "aegis", "holy", "guardian", "retribution",
                       "shield", "quickdraw", "triple", "six", "pistol", "sniper", "ready", "snack", "crossbow", "xmark"))
            return HolyGoldPalette;
        return SteelCyanPalette;
    }

    private static bool MatchesAny(string key, params string[] tokens)
    {
        for (var i = 0; i < tokens.Length; i++)
            if (key.IndexOf(tokens[i], StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    private static int LinkTerrainVfx(Dictionary<string, GameObject> builtByRaw)
    {
        var linked = 0;
        var byTerrainId = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
        foreach (var (rawName, terrainId) in TerrainVfxToId)
        {
            if (builtByRaw.TryGetValue(rawName, out var prefab))
                byTerrainId[terrainId] = prefab;
        }
        foreach (var guid in AssetDatabase.FindAssets("t:TerrainAssets"))
        {
            var assets = AssetDatabase.LoadAssetAtPath<TerrainAssets>(AssetDatabase.GUIDToAssetPath(guid));
            if (assets == null || string.IsNullOrEmpty(assets.Id)) continue;
            if (!byTerrainId.TryGetValue(assets.Id, out var prefab)) continue;
            assets.Prop = prefab;
            EditorUtility.SetDirty(assets);
            linked++;
        }
        return linked;
    }

    private static int LinkAbilityVfx(Dictionary<string, GameObject> builtByKey)
    {
        var configsByKey = LoadAbilityConfigsByKey();
        var linked = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:AbilityVisuals"))
        {
            var visuals = AssetDatabase.LoadAssetAtPath<AbilityVisuals>(AssetDatabase.GUIDToAssetPath(guid));
            if (visuals == null || string.IsNullOrEmpty(visuals.Id)) continue;
            var key = EntityModel.NormalizeAbilityKey(visuals.Id);
            if (!builtByKey.TryGetValue(key, out var prefab)) continue;
            visuals.Vfx = prefab;
            visuals.VfxAnchor = AnchorFor(key, configsByKey);
            EditorUtility.SetDirty(visuals);
            linked++;
        }
        return linked;
    }

    private static Dictionary<string, AbilityConfig> LoadAbilityConfigsByKey()
    {
        var result = new Dictionary<string, AbilityConfig>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in typeof(AbilityConfigs).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (field.GetValue(null) is not AbilityConfig config || string.IsNullOrEmpty(config.Id)) continue;
            result[EntityModel.NormalizeAbilityKey(config.Id)] = config;
        }
        return result;
    }

    private static VfxAnchor AnchorFor(string key, Dictionary<string, AbilityConfig> configsByKey)
    {
        if (!configsByKey.TryGetValue(key, out var config) || config.Targeting == null) return VfxAnchor.Caster;
        if (config.Targeting is FillTargetingOld) return VfxAnchor.Caster;
        return VfxAnchor.Target;
    }

    private static string ToPascalCase(string raw) =>
        string.Concat(raw.Split(new[] { '_', '-', ' ' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(part => char.ToUpperInvariant(part[0]) + part.Substring(1)));

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath)) return;
        var parts = folderPath.Split('/');
        var current = parts[0];
        for (var i = 1; i < parts.Length; i++)
        {
            var next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
