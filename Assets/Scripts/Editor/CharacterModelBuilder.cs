using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

public static class CharacterModelBuilder
{
    private const string Visuals = "Assets/Imports/Visuals/";
    private const string Classic = Visuals + "Models/Characters/";
    private const string Adventurers = Visuals + "kaykit-adventurers-2.0/";
    private const string Skeletons = Visuals + "kaykit-skeletons-1.1/";
    private const string Rigs = Visuals + "kaykit-rig-animations/";
    private const string Monsters = Visuals + "quaternius-animated-monsters/FBX/";
    private const string MediumGeneral = Rigs + "Rig_Medium_General.fbx";
    private const string MediumMovement = Rigs + "Rig_Medium_MovementBasic.fbx";
    private const string MediumMelee = Rigs + "Rig_Medium_CombatMelee.fbx";
    private const string MediumRanged = Rigs + "Rig_Medium_CombatRanged.fbx";
    private const string LargeGeneral = Rigs + "Rig_Large_General.fbx";
    private const string LargeMovement = Rigs + "Rig_Large_MovementBasic.fbx";
    private const string AnimationFolder = "Assets/Visuals/Animations";
    private const string IdleAnim = "anim_idle.fbx";
    private const string RunAnim = "anim_run.fbx";
    private const string StaggerAnim = "anim_stagger.fbx";
    private const string DeathAnim = "anim_death.fbx";
    private const string ControllerFolder = AnimationFolder + "/Controllers";
    private const string BaseControllerPath = ControllerFolder + "/EntityAnimator.controller";
    private const string PrefabFolder = "Assets/Prefabs/Characters";
    private const string MaterialFolder = "Assets/Visuals/Characters";
    private const float Scale = 0.5f;
    private const string ReferenceHuman = Adventurers + "Characters/Rogue_Hooded.fbx";

    private enum Family { Custom, Classic, Medium, Large, Monster }

    private sealed class Spec
    {
        public string Name;
        public string RawName;
        public string Model;
        public string Subfolder;
        public Family Family;
        public (string Prop, bool LeftHand)[] Props = { };
        public string IdleClip;
        public string RunClip;
        public string AttackClip;
        public float Height;
        public float Yaw;
        public string Texture;
    }

    private sealed class BaseController
    {
        public AnimatorController Controller;
        public AnimationClip Idle;
        public AnimationClip Run;
        public AnimationClip Casting;
        public AnimationClip Stagger;
        public AnimationClip Death;
        public readonly Dictionary<CasterAction, AnimationClip> Actions = new();
    }

    private static readonly Dictionary<(string Character, CasterAction Action), string> CustomActions = new()
    {
        { ("knight", CasterAction.MeleeSlice), "knight/knight_sword_slash.fbx" },
        { ("knight", CasterAction.BlockAttack), "knight/knight_shield_bash.fbx" },
    };

    private static readonly Dictionary<CasterAction, string> ClassicActions = new()
    {
        { CasterAction.MeleeChop, "1H_Melee_Attack_Chop" },
        { CasterAction.MeleeSlice, "1H_Melee_Attack_Slice_Horizontal" },
        { CasterAction.MeleeStab, "1H_Melee_Attack_Stab" },
        { CasterAction.HeavyChop, "2H_Melee_Attack_Chop" },
        { CasterAction.HeavySpin, "2H_Melee_Attack_Spin" },
        { CasterAction.DualStab, "Dualwield_Melee_Attack_Stab" },
        { CasterAction.BlockAttack, "Block_Attack" },
        { CasterAction.Spell, "Spellcast_Shoot" },
        { CasterAction.Summon, "Spellcast_Raise" },
        { CasterAction.Shoot, "1H_Ranged_Shoot" },
        { CasterAction.Bow, "2H_Ranged_Shoot" },
        { CasterAction.Throw, "Throw" },
        { CasterAction.UseItem, "Use_Item" },
    };

    private static readonly Dictionary<CasterAction, (string File, string Clip)> MediumActions = new()
    {
        { CasterAction.MeleeChop, (MediumMelee, "Melee_1H_Attack_Chop") },
        { CasterAction.MeleeSlice, (MediumMelee, "Melee_1H_Attack_Slice_Horizontal") },
        { CasterAction.MeleeStab, (MediumMelee, "Melee_1H_Attack_Stab") },
        { CasterAction.HeavyChop, (MediumMelee, "Melee_2H_Attack_Chop") },
        { CasterAction.HeavySpin, (MediumMelee, "Melee_2H_Attack_Spin") },
        { CasterAction.DualStab, (MediumMelee, "Melee_Dualwield_Attack_Stab") },
        { CasterAction.BlockAttack, (MediumMelee, "Melee_Block_Attack") },
        { CasterAction.Spell, (MediumRanged, "Ranged_Magic_Shoot") },
        { CasterAction.Summon, (MediumRanged, "Ranged_Magic_Summon") },
        { CasterAction.Shoot, (MediumRanged, "Ranged_1H_Shoot") },
        { CasterAction.Bow, (MediumRanged, "Ranged_Bow_Release") },
        { CasterAction.Throw, (MediumGeneral, "Throw") },
        { CasterAction.UseItem, (MediumGeneral, "Use_Item") },
    };

    private static Spec Custom(string rawName, string model) =>
        new() { Name = ToPascalCase(rawName), RawName = rawName.ToLowerInvariant(), Model = model, Family = Family.Custom };

    private static Spec Classic1(string name) => new() { Name = name, Family = Family.Classic };

    private static Spec Medium(string name, string model, params (string, bool)[] props) =>
        new() { Name = name, Model = model, Family = Family.Medium, Props = props };

    private static Spec Large(string name, string model, params (string, bool)[] props) =>
        new() { Name = name, Model = model, Family = Family.Large, Props = props };

    private static Spec Retextured(string texture, Spec spec)
    {
        spec.Texture = texture;
        return spec;
    }

    private static Spec Monster(string name, float height, string idle, string run, string attack, float yaw = 0f) =>
        new() { Name = name, Model = Monsters + name + ".fbx", Family = Family.Monster, Height = height,
                IdleClip = idle, RunClip = run, AttackClip = attack, Yaw = yaw };

    private static IEnumerable<Spec> DiscoverCustomCharacters()
    {
        if (!AssetDatabase.IsValidFolder(MaterialFolder)) yield break;
        var candidates = new List<Spec>();
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { MaterialFolder }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) continue;
            var relative = path.Substring(MaterialFolder.Length + 1);
            var dir = Path.GetDirectoryName(relative)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(dir) && dir.Split('/').Any(seg => seg.Equals("Animations", StringComparison.OrdinalIgnoreCase)))
                continue;
            var spec = Custom(Path.GetFileNameWithoutExtension(path), path);
            spec.Subfolder = string.IsNullOrEmpty(dir) ? null : dir;
            candidates.Add(spec);
        }

        // Prioritize parent folder assets over subfolder assets; skip subfolder duplicates.
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var spec in candidates
            .OrderBy(s => string.IsNullOrEmpty(s.Subfolder) ? 0 : 1)
            .ThenBy(s => s.Subfolder?.Count(c => c == '/') ?? 0)
            .ThenBy(s => s.Subfolder, StringComparer.OrdinalIgnoreCase)
            .ThenBy(s => s.RawName, StringComparer.OrdinalIgnoreCase))
        {
            if (seen.Add(spec.Name))
                yield return spec;
        }
    }

    private static string ToPascalCase(string raw) =>
        string.Concat(raw.Split(new[] { '_', '-', ' ' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(part => char.ToUpperInvariant(part[0]) + part.Substring(1)));

    private static string ToSnakeCase(string pascal) =>
        string.Concat(pascal.Select((c, i) => i > 0 && char.IsUpper(c) ? "_" + char.ToLowerInvariant(c) : char.ToLowerInvariant(c).ToString()));

    private static string ResolveAnimation(string relativePath)
    {
        var parentCandidate = $"{AnimationFolder}/{relativePath}";
        if (File.Exists(parentCandidate)) return parentCandidate;
        if (!Directory.Exists(AnimationFolder)) return null;
        foreach (var dir in Directory.GetDirectories(AnimationFolder).OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
        {
            var name = Path.GetFileName(dir);
            if (name.Equals("Controllers", StringComparison.OrdinalIgnoreCase)) continue;
            var subCandidate = $"{AnimationFolder}/{name}/{relativePath}";
            if (File.Exists(subCandidate)) return subCandidate;
        }
        return null;
    }

    private static string CustomClipPath(Spec spec, string suffix, string fallbackRelative)
    {
        if (!string.IsNullOrEmpty(spec.RawName))
        {
            var classClip = ResolveAnimation($"{spec.RawName}/{spec.RawName}_{suffix}.fbx");
            if (classClip != null) return classClip;
        }
        return ResolveAnimation(fallbackRelative) ?? $"{AnimationFolder}/{fallbackRelative}";
    }

    private static (string File, string Clip) IdleOf(Spec spec) => spec.Family switch
    {
        Family.Custom => (CustomClipPath(spec, "idle", IdleAnim), null),
        Family.Classic => (Classic + spec.Name + ".fbx", "Idle"),
        Family.Medium => (MediumGeneral, "Idle_A"),
        Family.Monster => (spec.Model, spec.IdleClip),
        _ => (LargeGeneral, "Idle_A"),
    };

    private static (string File, string Clip) CastingOf(Spec spec) => spec.Family switch
    {
        Family.Custom => (ResolveAnimation($"{spec.RawName}/{spec.RawName}_casting.fbx") ?? CustomClipPath(spec, "idle", IdleAnim), null),
        Family.Classic => (Classic + spec.Name + ".fbx", "Spellcasting"),
        Family.Medium => (MediumRanged, "Ranged_Magic_Spellcasting"),
        _ => IdleOf(spec),
    };

    private static (string File, string Clip) RunOf(Spec spec) => spec.Family switch
    {
        Family.Custom => (CustomClipPath(spec, "run", RunAnim), null),
        Family.Classic => (Classic + spec.Name + ".fbx", "Running_A"),
        Family.Medium => (MediumMovement, "Running_A"),
        Family.Monster => (spec.Model, spec.RunClip),
        _ => (LargeMovement, "Running_A"),
    };

    private static (string File, string Clip)? StaggerOf(Spec spec) => spec.Family switch
    {
        Family.Custom => (CustomClipPath(spec, "stagger", StaggerAnim), null),
        _ => null,
    };

    private static (string File, string Clip)? DeathOf(Spec spec) => spec.Family switch
    {
        Family.Custom => (CustomClipPath(spec, "death", DeathAnim), null),
        _ => null,
    };

    private static (string File, string Clip)? ActionOf(Spec spec, CasterAction action)
    {
        if (spec.Family == Family.Custom)
        {
            if (CustomActions.TryGetValue((spec.RawName, action), out var mapped))
            {
                var resolved = ResolveAnimation(mapped);
                if (resolved != null) return (resolved, null);
            }
            var actionClip = ResolveAnimation($"{spec.RawName}/{spec.RawName}_{ToSnakeCase(action.ToString())}.fbx");
            if (actionClip != null)
                return (actionClip, null);
            return null;
        }
        return spec.Family switch
        {
            Family.Classic when ClassicActions.TryGetValue(action, out var clip) => (Classic + spec.Name + ".fbx", clip),
            Family.Medium when MediumActions.TryGetValue(action, out var source) => source,
            Family.Monster => (spec.Model, spec.AttackClip),
            _ => null,
        };
    }

    private static readonly string[] LoopingClips = { "Idle", "Walking", "Running" };
    private static readonly CasterAction[] AllActions =
        Enum.GetValues(typeof(CasterAction)).Cast<CasterAction>().Where(a => a != CasterAction.None).ToArray();

    [MenuItem("Tools/Build Character Models")]
    private static void Build()
    {
        var specs = DiscoverCustomCharacters().ToArray();
        var loopByFile = new Dictionary<string, HashSet<string>>();
        foreach (var spec in specs)
        {
            foreach (var source in new[] { IdleOf(spec), RunOf(spec), CastingOf(spec) })
            {
                if (!loopByFile.TryGetValue(source.File, out var set)) loopByFile[source.File] = set = new HashSet<string>();
                set.Add(source.Clip);
            }
            foreach (var source in new[] { StaggerOf(spec), DeathOf(spec) }.Concat(AllActions.Select(a => ActionOf(spec, a))))
            {
                if (source is { } s && !loopByFile.ContainsKey(s.File))
                    loopByFile[s.File] = new HashSet<string>();
            }
        }
        foreach (var (file, loops) in loopByFile)
            ConfigureAnimationImport(file, loops);

        EnsureFolder(ControllerFolder);
        var baseController = BuildBaseController();
        var built = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
        var count = 0;
        foreach (var spec in specs)
        {
            var controller = BuildOverride(spec, baseController);
            var prefab = spec.Model == null ? Rewire(spec, controller) : BuildPrefab(spec, controller);
            if (prefab == null) continue;
            count++;
            if (string.IsNullOrEmpty(spec.Subfolder) || !built.ContainsKey(spec.Name))
                built[spec.Name] = prefab;
        }
        LinkBuiltPrefabs(built);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Characters] built {count} character prefabs in {PrefabFolder}");
    }

    private static void ConfigureAnimationImport(string path, HashSet<string> loops)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) return;
        var changed = false;
        if (path.StartsWith(AnimationFolder + "/", StringComparison.OrdinalIgnoreCase) && !importer.preserveHierarchy)
        {
            importer.preserveHierarchy = true;
            changed = true;
        }
        var hadExplicit = importer.clipAnimations.Length > 0;
        var clips = hadExplicit ? importer.clipAnimations : importer.defaultClipAnimations;
        var loopAll = loops.Contains(null);
        if (!hadExplicit) changed = true;
        foreach (var clip in clips)
        {
            var shouldLoop = loopAll || loops.Contains(clip.name) || LoopingClips.Any(prefix => clip.name.StartsWith(prefix));
            if (clip.loopTime == shouldLoop) continue;
            clip.loopTime = shouldLoop;
            changed = true;
        }
        if (!changed) return;
        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }

    private static AnimationClip CreatePlaceholder(AnimatorController controller, string name)
    {
        var clip = new AnimationClip { name = $"Placeholder_{name}" };
        AssetDatabase.AddObjectToAsset(clip, controller);
        return clip;
    }

    private static BaseController BuildBaseController()
    {
        AssetDatabase.DeleteAsset(BaseControllerPath);
        var controller = AnimatorController.CreateAnimatorControllerAtPath(BaseControllerPath);
        var result = new BaseController
        {
            Controller = controller,
            Idle = CreatePlaceholder(controller, "Idle"),
            Run = CreatePlaceholder(controller, "Run"),
            Casting = CreatePlaceholder(controller, "Casting"),
            Stagger = CreatePlaceholder(controller, "Stagger"),
            Death = CreatePlaceholder(controller, "Death"),
        };
        controller.AddParameter(EntityModel.MovingParameter, AnimatorControllerParameterType.Bool);
        controller.AddParameter(EntityModel.CastingParameter, AnimatorControllerParameterType.Bool);
        var machine = controller.layers[0].stateMachine;

        var idle = machine.AddState("Idle", new Vector3(300f, 0f));
        idle.motion = result.Idle;
        machine.defaultState = idle;
        var run = machine.AddState("Run", new Vector3(600f, 0f));
        run.motion = result.Run;
        Connect(idle, run, AnimatorConditionMode.If, EntityModel.MovingParameter);
        Connect(run, idle, AnimatorConditionMode.IfNot, EntityModel.MovingParameter);
        var casting = machine.AddState("Casting", new Vector3(300f, -120f));
        casting.motion = result.Casting;
        Connect(idle, casting, AnimatorConditionMode.If, EntityModel.CastingParameter);
        Connect(casting, idle, AnimatorConditionMode.IfNot, EntityModel.CastingParameter);

        var stagger = machine.AddState("Stagger", new Vector3(600f, -120f));
        stagger.motion = result.Stagger;
        var staggerExit = stagger.AddTransition(idle);
        staggerExit.hasExitTime = true;
        staggerExit.exitTime = 0.9f;
        staggerExit.duration = 0.1f;

        var death = machine.AddState("Death", new Vector3(900f, -120f));
        death.motion = result.Death;

        var row = 0;
        foreach (var action in AllActions)
        {
            var clip = CreatePlaceholder(controller, action.ToString());
            result.Actions[action] = clip;
            var state = machine.AddState(action.ToString(), new Vector3(300f + 250f * (row % 3), 120f + 60f * (row / 3)));
            state.motion = clip;
            var exit = state.AddTransition(idle);
            exit.hasExitTime = true;
            exit.exitTime = 0.9f;
            exit.duration = 0.1f;
            row++;
        }
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return result;
    }

    private static AnimatorOverrideController BuildOverride(Spec spec, BaseController baseController)
    {
        var folder = string.IsNullOrEmpty(spec.Subfolder) ? ControllerFolder : $"{AnimationFolder}/{spec.Subfolder}/Controllers";
        EnsureFolder(folder);
        var path = $"{folder}/{spec.Name}.overrideController";
        var idle = FindClip(IdleOf(spec));
        var clips = new List<KeyValuePair<AnimationClip, AnimationClip>>
        {
            new(baseController.Idle, idle),
            new(baseController.Run, FindClip(RunOf(spec))),
            new(baseController.Casting, FindClip(CastingOf(spec))),
            new(baseController.Stagger, StaggerOf(spec) is { } stagger ? FindClip(stagger) : idle),
            new(baseController.Death, DeathOf(spec) is { } death ? FindClip(death) : idle),
        };
        foreach (var (action, placeholder) in baseController.Actions)
            clips.Add(new(placeholder, ActionOf(spec, action) is { } source ? FindClip(source) : idle));
        var overrides = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
        if (overrides == null)
        {
            overrides = new AnimatorOverrideController(baseController.Controller) { name = spec.Name };
            AssetDatabase.CreateAsset(overrides, path);
        }
        else
        {
            overrides.runtimeAnimatorController = null;
            overrides.runtimeAnimatorController = baseController.Controller;
        }
        overrides.ApplyOverrides(clips);
        EditorUtility.SetDirty(overrides);
        return overrides;
    }

    private static void Connect(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, string parameter)
    {
        var transition = from.AddTransition(to);
        transition.hasExitTime = false;
        transition.duration = 0.1f;
        transition.AddCondition(mode, 0f, parameter);
    }

    private static AnimationClip FindClip((string File, string Clip) source)
    {
        var clips = AssetDatabase.LoadAllAssetsAtPath(source.File)
            .OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal));
        var clip = string.IsNullOrEmpty(source.Clip)
            ? clips.FirstOrDefault()
            : clips.FirstOrDefault(c => c.name == source.Clip);
        if (clip == null) Debug.LogError($"[Characters] clip '{source.Clip ?? "<first>"}' not found in {source.File}");
        return clip;
    }

    private static GameObject Rewire(Spec spec, RuntimeAnimatorController controller)
    {
        var path = $"{PrefabFolder}/{spec.Name}.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        Configure(root, controller);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
        return prefab;
    }

    private static GameObject BuildPrefab(Spec spec, RuntimeAnimatorController controller)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(spec.Model);
        if (model == null)
        {
            Debug.LogError($"[Characters] model not found: {spec.Model}");
            return null;
        }
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
        var root = Turned(instance, spec);
        root.name = spec.Name;
        root.transform.localScale = Vector3.one * ScaleOf(spec, root);
        Configure(root, instance, controller);
        if (spec.Texture != null) Retexture(root, spec);
        foreach (var (prop, leftHand) in spec.Props) Attach(root.transform, prop, leftHand ? "handslot.l" : "handslot.r");
        var folder = string.IsNullOrEmpty(spec.Subfolder) ? PrefabFolder : $"{PrefabFolder}/{spec.Subfolder}";
        EnsureFolder(folder);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{folder}/{spec.Name}.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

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

    // Our own models are authored at final size, so they keep the FBX/importer scale; vendored packs get normalized.
    private static float ScaleOf(Spec spec, GameObject root)
    {
        if (spec.Model.StartsWith(MaterialFolder + "/")) return 1f;
        if (spec.Height > 0f) return spec.Height * HumanHeight() / HeightOf(root);
        return Scale;
    }

    private static GameObject Turned(GameObject instance, Spec spec)
    {
        if (spec.Yaw == 0f) return instance;
        var root = new GameObject(spec.Name);
        instance.transform.SetParent(root.transform, false);
        instance.transform.localRotation = Quaternion.Euler(0f, spec.Yaw, 0f);
        return root;
    }

    private static float HumanHeight()
    {
        var human = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ReferenceHuman));
        var height = HeightOf(human) * Scale;
        Object.DestroyImmediate(human);
        return height;
    }

    private static float HeightOf(GameObject model)
    {
        var renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return 1f;
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        return bounds.size.y;
    }

    private static void Retexture(GameObject root, Spec spec)
    {
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(spec.Texture);
        var renderers = root.GetComponentsInChildren<Renderer>();
        if (texture == null || renderers.Length == 0)
        {
            Debug.LogError($"[Characters] can't retexture {spec.Name} with {spec.Texture}");
            return;
        }
        var source = renderers[0].sharedMaterial;
        var path = $"{MaterialFolder}/{spec.Name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(source);
            AssetDatabase.CreateAsset(material, path);
        }
        else material.CopyPropertiesFromMaterial(source);
        material.mainTexture = texture;
        EditorUtility.SetDirty(material);
        foreach (var renderer in renderers)
            renderer.sharedMaterials = renderer.sharedMaterials.Select(m => m == source ? material : m).ToArray();
    }

    private static void Configure(GameObject root, RuntimeAnimatorController controller) => Configure(root, root, controller);

    private static void Configure(GameObject root, GameObject rig, RuntimeAnimatorController controller)
    {
        if (!rig.TryGetComponent(out Animator animator)) animator = rig.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        if (!root.TryGetComponent(out EntityModel model)) model = root.AddComponent<EntityModel>();
        var serialized = new SerializedObject(model);
        serialized.FindProperty("_animator").objectReferenceValue = animator;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Attach(Transform root, string propPath, string slotName)
    {
        var slot = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == slotName);
        var prop = AssetDatabase.LoadAssetAtPath<GameObject>(propPath);
        if (slot == null || prop == null)
        {
            Debug.LogError($"[Characters] can't attach {propPath} to {slotName} on {root.name}");
            return;
        }
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prop, slot);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;
    }

    private static void LinkBuiltPrefabs(Dictionary<string, GameObject> built)
    {
        foreach (var guid in AssetDatabase.FindAssets("t:EntityAssets"))
        {
            var assets = AssetDatabase.LoadAssetAtPath<EntityAssets>(AssetDatabase.GUIDToAssetPath(guid));
            if (assets == null || string.IsNullOrEmpty(assets.Id)) continue;
            if (!built.TryGetValue(assets.Id.Replace(" ", ""), out var prefab)) continue;
            assets.Model3D = prefab;
            EditorUtility.SetDirty(assets);
        }
    }
}
