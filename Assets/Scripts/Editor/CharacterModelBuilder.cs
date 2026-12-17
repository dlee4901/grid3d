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
    private const string AscentAnim = "anim_ascent.fbx";
    private const string FlyingAnim = "anim_flying.fbx";
    private const string DescentAnim = "anim_descent.fbx";
    private const string PassingAnim = "anim_passing.fbx";
    private const string StaggerAnim = "anim_stagger.fbx";
    private const string StaggerForwardAnim = "anim_stagger_forward.fbx";
    private const string StaggerLeftAnim = "anim_stagger_left.fbx";
    private const string StaggerRightAnim = "anim_stagger_right.fbx";
    private const string StaggerForwardLeftAnim = "anim_stagger_forward_left.fbx";
    private const string StaggerForwardRightAnim = "anim_stagger_forward_right.fbx";
    private const string StaggerBackLeftAnim = "anim_stagger_backward_left.fbx";
    private const string StaggerBackRightAnim = "anim_stagger_backward_right.fbx";
    private const string DeathAnim = "anim_death.fbx";
    private const string DeathForwardAnim = "anim_death_forward.fbx";
    private const string DeathLeftAnim = "anim_death_left.fbx";
    private const string DeathRightAnim = "anim_death_right.fbx";
    private const string DeathForwardLeftAnim = "anim_death_forward_left.fbx";
    private const string DeathForwardRightAnim = "anim_death_forward_right.fbx";
    private const string DeathBackLeftAnim = "anim_death_backward_left.fbx";
    private const string DeathBackRightAnim = "anim_death_backward_right.fbx";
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
        public List<(string AbilityKey, string File)> AbilityClips = new();
    }

    private sealed class BaseController
    {
        public AnimatorController Controller;
        public AnimationClip Idle;
        public AnimationClip Run;
        public AnimationClip Ascent;
        public AnimationClip Flying;
        public AnimationClip Descent;
        public AnimationClip Passing;
        public AnimationClip Casting;
        public AnimationClip Stagger;
        public AnimationClip StaggerForward;
        public AnimationClip StaggerLeft;
        public AnimationClip StaggerRight;
        public AnimationClip StaggerForwardLeft;
        public AnimationClip StaggerForwardRight;
        public AnimationClip StaggerBackLeft;
        public AnimationClip StaggerBackRight;
        public AnimationClip Death;
        public AnimationClip DeathForward;
        public AnimationClip DeathLeft;
        public AnimationClip DeathRight;
        public AnimationClip DeathForwardLeft;
        public AnimationClip DeathForwardRight;
        public AnimationClip DeathBackLeft;
        public AnimationClip DeathBackRight;
        public readonly List<AnimationClip> AbilitySlots = new();
        public readonly Dictionary<CasterAction, AnimationClip> Actions = new();
    }

    private static readonly HashSet<string> ReservedClipSuffixes = new(StringComparer.OrdinalIgnoreCase)
    {
        "idle",
        "run",
        "casting",
        "ascent",
        "flying",
        "descent",
        "passing",
        "stagger",
        "stagger_forward",
        "stagger_left",
        "stagger_right",
        "stagger_forward_left",
        "stagger_forward_right",
        "stagger_backward_left",
        "stagger_backward_right",
        "death",
        "death_forward",
        "death_left",
        "death_right",
        "death_forward_left",
        "death_forward_right",
        "death_backward_left",
        "death_backward_right"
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
        new()
        {
            Name = ToPascalCase(rawName),
            RawName = rawName.ToLowerInvariant(),
            Model = model,
            Family = Family.Custom
        };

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

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var spec in candidates
            .OrderBy(s => string.IsNullOrEmpty(s.Subfolder) ? 0 : 1)
            .ThenBy(s => s.Subfolder?.Count(c => c == '/') ?? 0)
            .ThenBy(s => s.Subfolder, StringComparer.OrdinalIgnoreCase)
            .ThenBy(s => s.RawName, StringComparer.OrdinalIgnoreCase))
        {
            if (!seen.Add(spec.Name)) continue;
            spec.AbilityClips = DiscoverAbilityClips(spec.RawName);
            yield return spec;
        }
    }

    private static List<(string AbilityKey, string File)> DiscoverAbilityClips(string rawName)
    {
        var found = new List<(string AbilityKey, string File)>();
        if (string.IsNullOrEmpty(rawName) || !Directory.Exists(AnimationFolder)) return found;

        var searchDirs = new List<string> { $"{AnimationFolder}/{rawName}" };
        foreach (var dir in Directory.GetDirectories(AnimationFolder).OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
        {
            var name = Path.GetFileName(dir);
            if (name.Equals("Controllers", StringComparison.OrdinalIgnoreCase)) continue;
            if (name.Equals(rawName, StringComparison.OrdinalIgnoreCase)) continue;
            searchDirs.Add($"{AnimationFolder}/{name}/{rawName}");
        }

        var prefix = rawName + "_";
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var dir in searchDirs)
        {
            if (!Directory.Exists(dir)) continue;
            foreach (var file in Directory.GetFiles(dir, "*.fbx").OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
            {
                var stem = Path.GetFileNameWithoutExtension(file);
                if (!stem.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                var suffix = stem.Substring(prefix.Length);
                if (string.IsNullOrEmpty(suffix) || ReservedClipSuffixes.Contains(suffix)) continue;
                var key = EntityModel.NormalizeAbilityKey(suffix);
                if (!seen.Add(key)) continue;
                found.Add((key, file.Replace('\\', '/')));
            }
        }
        return found;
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

    private static (string File, string Clip)? OptionalCustomClip(Spec spec, string suffix, string fallbackRelative)
    {
        if (spec.Family != Family.Custom) return null;
        var path = CustomClipPath(spec, suffix, fallbackRelative);
        return File.Exists(path) ? (path, null) : null;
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

    private static (string File, string Clip)? ActionOf(Spec spec, CasterAction action)
    {
        if (spec.Family == Family.Custom)
        {
            var actionClip = ResolveAnimation($"{spec.RawName}/{spec.RawName}_{ToSnakeCase(action.ToString())}.fbx");
            if (actionClip != null) return (actionClip, null);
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

    private static readonly string[] LoopingClips = { "Idle", "Walking", "Running", "Flying", "Passing" };
    private static readonly CasterAction[] AllActions =
        Enum.GetValues(typeof(CasterAction)).Cast<CasterAction>().Where(a => a != CasterAction.None).ToArray();

    [MenuItem("Tools/Build Character Models")]
    public static void Build()
    {
        var specs = DiscoverCustomCharacters().ToArray();
        var loopByFile = new Dictionary<string, HashSet<string>>();
        foreach (var spec in specs)
        {
            var loopingSources = new List<(string File, string Clip)>
            {
                IdleOf(spec),
                RunOf(spec),
                CastingOf(spec)
            };
            if (OptionalCustomClip(spec, "flying", FlyingAnim) is { } flying) loopingSources.Add(flying);
            if (OptionalCustomClip(spec, "passing", PassingAnim) is { } passing) loopingSources.Add(passing);
            foreach (var source in loopingSources)
            {
                if (!loopByFile.TryGetValue(source.File, out var set)) loopByFile[source.File] = set = new HashSet<string>();
                set.Add(source.Clip);
            }

            var oneShotSources = new List<(string File, string Clip)?>
            {
                OptionalCustomClip(spec, "ascent", AscentAnim),
                OptionalCustomClip(spec, "descent", DescentAnim),
                OptionalCustomClip(spec, "stagger", StaggerAnim),
                OptionalCustomClip(spec, "stagger_forward", StaggerForwardAnim),
                OptionalCustomClip(spec, "stagger_left", StaggerLeftAnim),
                OptionalCustomClip(spec, "stagger_right", StaggerRightAnim),
                OptionalCustomClip(spec, "stagger_forward_left", StaggerForwardLeftAnim),
                OptionalCustomClip(spec, "stagger_forward_right", StaggerForwardRightAnim),
                OptionalCustomClip(spec, "stagger_backward_left", StaggerBackLeftAnim),
                OptionalCustomClip(spec, "stagger_backward_right", StaggerBackRightAnim),
                OptionalCustomClip(spec, "death", DeathAnim),
                OptionalCustomClip(spec, "death_forward", DeathForwardAnim),
                OptionalCustomClip(spec, "death_left", DeathLeftAnim),
                OptionalCustomClip(spec, "death_right", DeathRightAnim),
                OptionalCustomClip(spec, "death_forward_left", DeathForwardLeftAnim),
                OptionalCustomClip(spec, "death_forward_right", DeathForwardRightAnim),
                OptionalCustomClip(spec, "death_backward_left", DeathBackLeftAnim),
                OptionalCustomClip(spec, "death_backward_right", DeathBackRightAnim)
            };
            foreach (var action in AllActions) oneShotSources.Add(ActionOf(spec, action));
            foreach (var (_, file) in spec.AbilityClips) oneShotSources.Add((file, null));
            foreach (var source in oneShotSources)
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
            var bindings = new List<EntityModel.AbilityBinding>();
            var controller = BuildOverride(spec, baseController, bindings);
            var prefab = spec.Model == null ? Rewire(spec, controller, bindings) : BuildPrefab(spec, controller, bindings);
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
            Ascent = CreatePlaceholder(controller, EntityModel.AscentState),
            Flying = CreatePlaceholder(controller, EntityModel.FlyingState),
            Descent = CreatePlaceholder(controller, EntityModel.DescentState),
            Passing = CreatePlaceholder(controller, EntityModel.PassingState),
            Casting = CreatePlaceholder(controller, "Casting"),
            Stagger = CreatePlaceholder(controller, EntityModel.StaggerState),
            StaggerForward = CreatePlaceholder(controller, EntityModel.StaggerForwardState),
            StaggerLeft = CreatePlaceholder(controller, EntityModel.StaggerLeftState),
            StaggerRight = CreatePlaceholder(controller, EntityModel.StaggerRightState),
            StaggerForwardLeft = CreatePlaceholder(controller, EntityModel.StaggerForwardLeftState),
            StaggerForwardRight = CreatePlaceholder(controller, EntityModel.StaggerForwardRightState),
            StaggerBackLeft = CreatePlaceholder(controller, EntityModel.StaggerBackLeftState),
            StaggerBackRight = CreatePlaceholder(controller, EntityModel.StaggerBackRightState),
            Death = CreatePlaceholder(controller, EntityModel.DeathState),
            DeathForward = CreatePlaceholder(controller, EntityModel.DeathForwardState),
            DeathLeft = CreatePlaceholder(controller, EntityModel.DeathLeftState),
            DeathRight = CreatePlaceholder(controller, EntityModel.DeathRightState),
            DeathForwardLeft = CreatePlaceholder(controller, EntityModel.DeathForwardLeftState),
            DeathForwardRight = CreatePlaceholder(controller, EntityModel.DeathForwardRightState),
            DeathBackLeft = CreatePlaceholder(controller, EntityModel.DeathBackLeftState),
            DeathBackRight = CreatePlaceholder(controller, EntityModel.DeathBackRightState),
        };
        controller.AddParameter(EntityModel.MovingParameter, AnimatorControllerParameterType.Bool);
        controller.AddParameter(EntityModel.FlyingParameter, AnimatorControllerParameterType.Bool);
        controller.AddParameter(EntityModel.PassingParameter, AnimatorControllerParameterType.Bool);
        controller.AddParameter(EntityModel.CastingParameter, AnimatorControllerParameterType.Bool);
        var machine = controller.layers[0].stateMachine;

        var idle = machine.AddState("Idle", new Vector3(300f, 0f));
        idle.motion = result.Idle;
        machine.defaultState = idle;

        var run = machine.AddState("Run", new Vector3(600f, 0f));
        run.motion = result.Run;
        Connect(idle, run, AnimatorConditionMode.If, EntityModel.MovingParameter);
        Connect(run, idle, AnimatorConditionMode.IfNot, EntityModel.MovingParameter);

        var passing = machine.AddState(EntityModel.PassingState, new Vector3(600f, 60f));
        passing.motion = result.Passing;
        Connect(idle, passing, AnimatorConditionMode.If, EntityModel.PassingParameter);
        Connect(run, passing, AnimatorConditionMode.If, EntityModel.PassingParameter);
        Connect(passing, run, AnimatorConditionMode.If, EntityModel.MovingParameter);
        Connect(passing, idle, AnimatorConditionMode.IfNot, EntityModel.PassingParameter);

        var ascent = machine.AddState(EntityModel.AscentState, new Vector3(900f, 0f));
        ascent.motion = result.Ascent;
        var flying = machine.AddState(EntityModel.FlyingState, new Vector3(1150f, 0f));
        flying.motion = result.Flying;
        var descent = machine.AddState(EntityModel.DescentState, new Vector3(900f, 60f));
        descent.motion = result.Descent;
        Connect(idle, ascent, AnimatorConditionMode.If, EntityModel.FlyingParameter);
        var ascentToFly = ascent.AddTransition(flying);
        ascentToFly.hasExitTime = true;
        ascentToFly.exitTime = 0.85f;
        ascentToFly.duration = 0.1f;
        Connect(ascent, descent, AnimatorConditionMode.IfNot, EntityModel.FlyingParameter);
        Connect(flying, descent, AnimatorConditionMode.IfNot, EntityModel.FlyingParameter);
        var descentToIdle = descent.AddTransition(idle);
        descentToIdle.hasExitTime = true;
        descentToIdle.exitTime = 0.9f;
        descentToIdle.duration = 0.1f;

        var casting = machine.AddState("Casting", new Vector3(300f, -120f));
        casting.motion = result.Casting;
        Connect(idle, casting, AnimatorConditionMode.If, EntityModel.CastingParameter);
        Connect(casting, idle, AnimatorConditionMode.IfNot, EntityModel.CastingParameter);

        AddOneShotState(machine, idle, EntityModel.StaggerState, result.Stagger, new Vector3(600f, -120f));
        AddOneShotState(machine, idle, EntityModel.StaggerForwardState, result.StaggerForward, new Vector3(600f, -180f));
        AddOneShotState(machine, idle, EntityModel.StaggerLeftState, result.StaggerLeft, new Vector3(600f, -240f));
        AddOneShotState(machine, idle, EntityModel.StaggerRightState, result.StaggerRight, new Vector3(600f, -300f));
        AddOneShotState(machine, idle, EntityModel.StaggerForwardLeftState, result.StaggerForwardLeft, new Vector3(600f, -360f));
        AddOneShotState(machine, idle, EntityModel.StaggerForwardRightState, result.StaggerForwardRight, new Vector3(600f, -420f));
        AddOneShotState(machine, idle, EntityModel.StaggerBackLeftState, result.StaggerBackLeft, new Vector3(600f, -480f));
        AddOneShotState(machine, idle, EntityModel.StaggerBackRightState, result.StaggerBackRight, new Vector3(600f, -540f));

        AddTerminalState(machine, EntityModel.DeathState, result.Death, new Vector3(900f, -120f));
        AddTerminalState(machine, EntityModel.DeathForwardState, result.DeathForward, new Vector3(900f, -180f));
        AddTerminalState(machine, EntityModel.DeathLeftState, result.DeathLeft, new Vector3(900f, -240f));
        AddTerminalState(machine, EntityModel.DeathRightState, result.DeathRight, new Vector3(900f, -300f));
        AddTerminalState(machine, EntityModel.DeathForwardLeftState, result.DeathForwardLeft, new Vector3(900f, -360f));
        AddTerminalState(machine, EntityModel.DeathForwardRightState, result.DeathForwardRight, new Vector3(900f, -420f));
        AddTerminalState(machine, EntityModel.DeathBackLeftState, result.DeathBackLeft, new Vector3(900f, -480f));
        AddTerminalState(machine, EntityModel.DeathBackRightState, result.DeathBackRight, new Vector3(900f, -540f));

        for (var i = 0; i < EntityModel.AbilitySlotCount; i++)
        {
            var stateName = $"{EntityModel.AbilityStatePrefix}{i}";
            var clip = CreatePlaceholder(controller, stateName);
            result.AbilitySlots.Add(clip);
            AddOneShotState(machine, idle, stateName, clip, new Vector3(0f, 120f + 60f * i));
        }

        var row = 0;
        foreach (var action in AllActions)
        {
            var clip = CreatePlaceholder(controller, action.ToString());
            result.Actions[action] = clip;
            AddOneShotState(machine, idle, action.ToString(), clip, new Vector3(300f + 250f * (row % 3), 120f + 60f * (row / 3)));
            row++;
        }
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return result;
    }

    private static void AddOneShotState(AnimatorStateMachine machine, AnimatorState idle, string name, AnimationClip clip, Vector3 position)
    {
        var state = machine.AddState(name, position);
        state.motion = clip;
        var exit = state.AddTransition(idle);
        exit.hasExitTime = true;
        exit.exitTime = 0.9f;
        exit.duration = 0.1f;
    }

    private static void AddTerminalState(AnimatorStateMachine machine, string name, AnimationClip clip, Vector3 position)
    {
        var state = machine.AddState(name, position);
        state.motion = clip;
    }

    private static AnimatorOverrideController BuildOverride(Spec spec, BaseController baseController,
                                                            List<EntityModel.AbilityBinding> bindings)
    {
        var folder = string.IsNullOrEmpty(spec.Subfolder) ? ControllerFolder : $"{AnimationFolder}/{spec.Subfolder}/Controllers";
        EnsureFolder(folder);
        var path = $"{folder}/{spec.Name}.overrideController";
        var idle = FindClip(IdleOf(spec));
        var run = FindClip(RunOf(spec));
        var stagger = OptionalClip(spec, "stagger", StaggerAnim, idle);
        var death = OptionalClip(spec, "death", DeathAnim, idle);
        var clips = new List<KeyValuePair<AnimationClip, AnimationClip>>
        {
            new(baseController.Idle, idle),
            new(baseController.Run, run),
            new(baseController.Ascent, OptionalClip(spec, "ascent", AscentAnim, run)),
            new(baseController.Flying, OptionalClip(spec, "flying", FlyingAnim, run)),
            new(baseController.Descent, OptionalClip(spec, "descent", DescentAnim, idle)),
            new(baseController.Passing, OptionalClip(spec, "passing", PassingAnim, run)),
            new(baseController.Casting, FindClip(CastingOf(spec))),
            new(baseController.Stagger, stagger),
            new(baseController.StaggerForward, OptionalClip(spec, "stagger_forward", StaggerForwardAnim, stagger)),
            new(baseController.StaggerLeft, OptionalClip(spec, "stagger_left", StaggerLeftAnim, stagger)),
            new(baseController.StaggerRight, OptionalClip(spec, "stagger_right", StaggerRightAnim, stagger)),
            new(baseController.StaggerForwardLeft, OptionalClip(spec, "stagger_forward_left", StaggerForwardLeftAnim, stagger)),
            new(baseController.StaggerForwardRight, OptionalClip(spec, "stagger_forward_right", StaggerForwardRightAnim, stagger)),
            new(baseController.StaggerBackLeft, OptionalClip(spec, "stagger_backward_left", StaggerBackLeftAnim, stagger)),
            new(baseController.StaggerBackRight, OptionalClip(spec, "stagger_backward_right", StaggerBackRightAnim, stagger)),
            new(baseController.Death, death),
            new(baseController.DeathForward, OptionalClip(spec, "death_forward", DeathForwardAnim, death)),
            new(baseController.DeathLeft, OptionalClip(spec, "death_left", DeathLeftAnim, death)),
            new(baseController.DeathRight, OptionalClip(spec, "death_right", DeathRightAnim, death)),
            new(baseController.DeathForwardLeft, OptionalClip(spec, "death_forward_left", DeathForwardLeftAnim, death)),
            new(baseController.DeathForwardRight, OptionalClip(spec, "death_forward_right", DeathForwardRightAnim, death)),
            new(baseController.DeathBackLeft, OptionalClip(spec, "death_backward_left", DeathBackLeftAnim, death)),
            new(baseController.DeathBackRight, OptionalClip(spec, "death_backward_right", DeathBackRightAnim, death)),
        };

        for (var i = 0; i < baseController.AbilitySlots.Count; i++)
        {
            var placeholder = baseController.AbilitySlots[i];
            if (i < spec.AbilityClips.Count)
            {
                var (abilityKey, file) = spec.AbilityClips[i];
                var clip = FindClip((file, null));
                clips.Add(new(placeholder, clip ?? idle));
                if (clip != null)
                {
                    bindings.Add(new EntityModel.AbilityBinding
                    {
                        AbilityKey = abilityKey,
                        StateName = $"{EntityModel.AbilityStatePrefix}{i}"
                    });
                }
            }
            else
            {
                clips.Add(new(placeholder, idle));
            }
        }
        if (spec.AbilityClips.Count > baseController.AbilitySlots.Count)
            Debug.LogWarning($"[Characters] {spec.Name} has {spec.AbilityClips.Count} ability clips; only {baseController.AbilitySlots.Count} slots available");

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

    private static AnimationClip OptionalClip(Spec spec, string suffix, string fallbackRelative, AnimationClip fallback)
    {
        if (OptionalCustomClip(spec, suffix, fallbackRelative) is not { } source) return fallback;
        return FindClip(source) ?? fallback;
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

    private static GameObject Rewire(Spec spec, RuntimeAnimatorController controller, List<EntityModel.AbilityBinding> bindings)
    {
        var path = $"{PrefabFolder}/{spec.Name}.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        Configure(root, root, controller, bindings);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
        return prefab;
    }

    private static GameObject BuildPrefab(Spec spec, RuntimeAnimatorController controller, List<EntityModel.AbilityBinding> bindings)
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
        Configure(root, instance, controller, bindings);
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

    private static void Configure(GameObject root, GameObject rig, RuntimeAnimatorController controller,
                                  List<EntityModel.AbilityBinding> bindings)
    {
        if (!rig.TryGetComponent(out Animator animator)) animator = rig.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        if (!root.TryGetComponent(out EntityModel model)) model = root.AddComponent<EntityModel>();
        var serialized = new SerializedObject(model);
        serialized.FindProperty("_animator").objectReferenceValue = animator;
        var abilitiesProperty = serialized.FindProperty("_abilities");
        abilitiesProperty.arraySize = bindings.Count;
        for (var i = 0; i < bindings.Count; i++)
        {
            var element = abilitiesProperty.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("AbilityKey").stringValue = bindings[i].AbilityKey;
            element.FindPropertyRelative("StateName").stringValue = bindings[i].StateName;
        }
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
