using System;
using System.Collections.Generic;
using UnityEngine;

public class EntityModel : LoggableBehaviour
{
    public enum Pose { Idle, Moving, Ascending, Flying, Descending, Passing, Casting }
    public enum HitDirection { Back, Forward, Left, Right, ForwardLeft, ForwardRight, BackLeft, BackRight }

    [Serializable]
    public struct AbilityBinding
    {
        public string AbilityKey;
        public string StateName;
    }

    public const string MovingParameter = "Moving";
    public const string FlyingParameter = "Flying";
    public const string PassingParameter = "Passing";
    public const string CastingParameter = "Casting";
    public const string StaggerState = "Stagger";
    public const string StaggerForwardState = "StaggerForward";
    public const string StaggerLeftState = "StaggerLeft";
    public const string StaggerRightState = "StaggerRight";
    public const string StaggerForwardLeftState = "StaggerForwardLeft";
    public const string StaggerForwardRightState = "StaggerForwardRight";
    public const string StaggerBackLeftState = "StaggerBackLeft";
    public const string StaggerBackRightState = "StaggerBackRight";
    public const string DeathState = "Death";
    public const string DeathForwardState = "DeathForward";
    public const string DeathLeftState = "DeathLeft";
    public const string DeathRightState = "DeathRight";
    public const string DeathForwardLeftState = "DeathForwardLeft";
    public const string DeathForwardRightState = "DeathForwardRight";
    public const string DeathBackLeftState = "DeathBackLeft";
    public const string DeathBackRightState = "DeathBackRight";
    public const string AscentState = "Ascent";
    public const string FlyingState = "Flying";
    public const string DescentState = "Descent";
    public const string PassingState = "Passing";
    public const string AbilityStatePrefix = "Ability";
    public const int AbilitySlotCount = 6;

    private const float ActionBlendSeconds = 0.05f;
    private const float DefaultDeathSeconds = 1f;
    private const float StepsPerRunCycle = 4f;
    private static readonly int RunHash = Animator.StringToHash("Run");
    private static readonly int MovingHash = Animator.StringToHash(MovingParameter);
    private static readonly int FlyingHash = Animator.StringToHash(FlyingParameter);
    private static readonly int PassingHash = Animator.StringToHash(PassingParameter);
    private static readonly int CastingHash = Animator.StringToHash(CastingParameter);

    [SerializeField] private Animator _animator;
    [SerializeField] private List<AbilityBinding> _abilities = new();

    private readonly List<AnimatorClipInfo> _clipBuffer = new();
    private Dictionary<string, string> _abilityStates;
    private float _runCycleSeconds;
    private bool _dead;
    private Pose _lastPose;

    public static string NormalizeAbilityKey(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return string.Empty;
        var chars = new char[raw.Length];
        var length = 0;
        for (var i = 0; i < raw.Length; i++)
        {
            var c = raw[i];
            if (char.IsLetterOrDigit(c))
            {
                chars[length] = char.ToLowerInvariant(c);
                length++;
            }
        }
        return new string(chars, 0, length);
    }

    public void SetPose(Pose pose, float secondsPerStep, float phaseSeconds = 0f)
    {
        if (!isActiveAndEnabled || _dead || _animator == null) return;
        var acting = IsActing;
        var isFlyingPose = pose == Pose.Ascending || pose == Pose.Flying;
        _animator.SetBool(MovingHash, pose == Pose.Moving);
        _animator.SetBool(FlyingHash, isFlyingPose);
        _animator.SetBool(PassingHash, pose == Pose.Passing);
        _animator.SetBool(CastingHash, pose == Pose.Casting);
        if (acting)
        {
            _animator.speed = 1f;
            _lastPose = pose;
            return;
        }
        if (pose == Pose.Ascending)
        {
            _animator.speed = PhaseSpeed(AscentState, phaseSeconds);
            if (_lastPose != Pose.Ascending) _animator.CrossFadeInFixedTime(AscentState, ActionBlendSeconds);
        }
        else if (pose == Pose.Flying)
        {
            _animator.speed = 1f;
            if (_lastPose != Pose.Flying) _animator.CrossFadeInFixedTime(FlyingState, ActionBlendSeconds);
        }
        else if (pose == Pose.Descending)
        {
            _animator.speed = PhaseSpeed(DescentState, phaseSeconds);
            if (_lastPose != Pose.Descending) _animator.CrossFadeInFixedTime(DescentState, ActionBlendSeconds);
        }
        else if (pose == Pose.Moving)
        {
            _animator.speed = RunSpeed(secondsPerStep);
        }
        else
        {
            _animator.speed = 1f;
        }
        _lastPose = pose;
    }

    private float PhaseSpeed(string state, float targetSeconds)
    {
        if (targetSeconds <= 0f) return 1f;
        var clipSeconds = ClipSecondsFor(state, targetSeconds);
        if (clipSeconds <= 0f) return 1f;
        return clipSeconds / targetSeconds;
    }

    private float RunSpeed(float secondsPerStep)
    {
        if (_runCycleSeconds <= 0f) _runCycleSeconds = RunCycleSeconds();
        if (_runCycleSeconds <= 0f) return 1f;
        return _runCycleSeconds / StepsPerRunCycle / secondsPerStep;
    }

    private float RunCycleSeconds()
    {
        if (_animator == null) return 0f;
        if (_animator.GetCurrentAnimatorStateInfo(0).shortNameHash == RunHash)
        {
            _animator.GetCurrentAnimatorClipInfo(0, _clipBuffer);
            return ClipSeconds(_clipBuffer);
        }
        if (_animator.GetNextAnimatorStateInfo(0).shortNameHash == RunHash)
        {
            _animator.GetNextAnimatorClipInfo(0, _clipBuffer);
            return ClipSeconds(_clipBuffer);
        }
        return 0f;
    }

    private static float ClipSeconds(List<AnimatorClipInfo> clips)
    {
        if (clips.Count == 0) return 0f;
        return clips[0].clip.length;
    }

    private int _actionHash;
    private int _actionFrame;

    public bool IsActing
    {
        get
        {
            if (_actionHash == 0 || !isActiveAndEnabled || _dead || _animator == null) return false;
            if (Time.frameCount <= _actionFrame + 1) return true;
            if (_animator.GetCurrentAnimatorStateInfo(0).shortNameHash == _actionHash) return true;
            if (_animator.GetNextAnimatorStateInfo(0).shortNameHash == _actionHash) return true;
            _actionHash = 0;
            return false;
        }
    }

    public void PlayAbility(string abilityId, CasterAction fallback)
    {
        if (!isActiveAndEnabled || _dead) return;
        EnsureAbilityLookup();
        var key = NormalizeAbilityKey(abilityId);
        if (_abilityStates.TryGetValue(key, out var stateName))
        {
            PlayState(stateName);
            return;
        }
        Play(fallback);
    }

    public void Play(CasterAction action)
    {
        if (action == CasterAction.None || !isActiveAndEnabled || _dead) return;
        PlayState(action.ToString());
    }

    public void PlayStagger(HitDirection direction = HitDirection.Back)
    {
        if (!isActiveAndEnabled || _dead) return;
        PlayState(ResolveStaggerState(direction));
    }

    public float PlayDeath(HitDirection direction = HitDirection.Back)
    {
        if (!isActiveAndEnabled || _dead) return 0f;
        _dead = true;
        _actionHash = 0;
        _lastPose = Pose.Idle;
        if (_animator == null) return 0f;
        _animator.speed = 1f;
        _animator.SetBool(MovingHash, false);
        _animator.SetBool(FlyingHash, false);
        _animator.SetBool(PassingHash, false);
        _animator.SetBool(CastingHash, false);
        var state = ResolveDeathState(direction);
        _animator.CrossFadeInFixedTime(state, ActionBlendSeconds);
        return ClipSecondsFor(state, DefaultDeathSeconds);
    }

    private void EnsureAbilityLookup()
    {
        if (_abilityStates != null) return;
        _abilityStates = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < _abilities.Count; i++)
        {
            var binding = _abilities[i];
            if (string.IsNullOrEmpty(binding.AbilityKey) || string.IsNullOrEmpty(binding.StateName)) continue;
            _abilityStates[binding.AbilityKey] = binding.StateName;
        }
    }

    private string ResolveStaggerState(HitDirection direction)
    {
        switch (direction)
        {
            case HitDirection.Forward: return ResolveState(StaggerForwardState, null, StaggerState);
            case HitDirection.Left: return ResolveState(StaggerLeftState, null, StaggerState);
            case HitDirection.Right: return ResolveState(StaggerRightState, null, StaggerState);
            case HitDirection.ForwardLeft: return ResolveState(StaggerForwardLeftState, StaggerForwardState, StaggerState);
            case HitDirection.ForwardRight: return ResolveState(StaggerForwardRightState, StaggerForwardState, StaggerState);
            case HitDirection.BackLeft: return ResolveState(StaggerBackLeftState, null, StaggerState);
            case HitDirection.BackRight: return ResolveState(StaggerBackRightState, null, StaggerState);
            default: return StaggerState;
        }
    }

    private string ResolveDeathState(HitDirection direction)
    {
        switch (direction)
        {
            case HitDirection.Forward: return ResolveState(DeathForwardState, null, DeathState);
            case HitDirection.Left: return ResolveState(DeathLeftState, null, DeathState);
            case HitDirection.Right: return ResolveState(DeathRightState, null, DeathState);
            case HitDirection.ForwardLeft: return ResolveState(DeathForwardLeftState, DeathForwardState, DeathState);
            case HitDirection.ForwardRight: return ResolveState(DeathForwardRightState, DeathForwardState, DeathState);
            case HitDirection.BackLeft: return ResolveState(DeathBackLeftState, null, DeathState);
            case HitDirection.BackRight: return ResolveState(DeathBackRightState, null, DeathState);
            default: return DeathState;
        }
    }

    private string ResolveState(string preferred, string fallback, string defaultState)
    {
        if (_animator == null) return defaultState;
        if (!string.IsNullOrEmpty(preferred) && _animator.HasState(0, Animator.StringToHash(preferred))) return preferred;
        if (!string.IsNullOrEmpty(fallback) && _animator.HasState(0, Animator.StringToHash(fallback))) return fallback;
        return defaultState;
    }

    private void PlayState(string state)
    {
        if (_animator == null) return;
        _actionHash = Animator.StringToHash(state);
        _actionFrame = Time.frameCount;
        _lastPose = Pose.Idle;
        _animator.speed = 1f;
        _animator.CrossFadeInFixedTime(state, ActionBlendSeconds);
    }

    private float ClipSecondsFor(string state, float fallback)
    {
        if (_animator != null && _animator.runtimeAnimatorController is AnimatorOverrideController overrides)
        {
            var clip = overrides[$"Placeholder_{state}"];
            if (clip != null && clip.length > 0f) return clip.length;
        }
        return fallback;
    }
}
