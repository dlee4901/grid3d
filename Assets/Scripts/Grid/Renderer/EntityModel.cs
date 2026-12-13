using System.Collections.Generic;
using UnityEngine;

public class EntityModel : LoggableBehaviour
{
    public enum Pose { Idle, Moving, Casting }

    public const string MovingParameter = "Moving";
    public const string CastingParameter = "Casting";
    public const string StaggerState = "Stagger";
    public const string DeathState = "Death";

    private const float ActionBlendSeconds = 0.05f;
    private const float DefaultDeathSeconds = 1f;
    private const float StepsPerRunCycle = 4f;
    private static readonly int RunHash = Animator.StringToHash("Run");
    private static readonly int MovingHash = Animator.StringToHash(MovingParameter);
    private static readonly int CastingHash = Animator.StringToHash(CastingParameter);

    [SerializeField] private Animator _animator;

    private readonly List<AnimatorClipInfo> _clipBuffer = new();
    private float _runCycleSeconds;
    private bool _dead;

    public void SetPose(Pose pose, float secondsPerStep)
    {
        if (!isActiveAndEnabled || _dead) return;
        _animator.speed = pose == Pose.Moving ? RunSpeed(secondsPerStep) : 1f;
        _animator.SetBool(MovingHash, pose == Pose.Moving);
        _animator.SetBool(CastingHash, pose == Pose.Casting);
    }

    private float RunSpeed(float secondsPerStep)
    {
        if (_runCycleSeconds <= 0f) _runCycleSeconds = RunCycleSeconds();
        if (_runCycleSeconds <= 0f) return 1f;
        return _runCycleSeconds / StepsPerRunCycle / secondsPerStep;
    }

    private float RunCycleSeconds()
    {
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
            if (_actionHash == 0 || !isActiveAndEnabled || _dead) return false;
            if (Time.frameCount <= _actionFrame + 1) return true;
            if (_animator.GetCurrentAnimatorStateInfo(0).shortNameHash == _actionHash) return true;
            if (_animator.GetNextAnimatorStateInfo(0).shortNameHash == _actionHash) return true;
            _actionHash = 0;
            return false;
        }
    }

    public void Play(CasterAction action)
    {
        if (action == CasterAction.None || !isActiveAndEnabled || _dead) return;
        PlayState(action.ToString());
    }

    public void PlayStagger()
    {
        if (!isActiveAndEnabled || _dead) return;
        PlayState(StaggerState);
    }

    public float PlayDeath()
    {
        if (!isActiveAndEnabled || _dead) return 0f;
        _dead = true;
        _actionHash = 0;
        _animator.speed = 1f;
        _animator.SetBool(MovingHash, false);
        _animator.SetBool(CastingHash, false);
        _animator.CrossFadeInFixedTime(DeathState, ActionBlendSeconds);
        return DeathClipSeconds();
    }

    private void PlayState(string state)
    {
        _actionHash = Animator.StringToHash(state);
        _actionFrame = Time.frameCount;
        _animator.CrossFadeInFixedTime(state, ActionBlendSeconds);
    }

    private float DeathClipSeconds()
    {
        if (_animator.runtimeAnimatorController is AnimatorOverrideController overrides)
        {
            var clip = overrides[$"Placeholder_{DeathState}"];
            if (clip != null && clip.length > 0f) return clip.length;
        }
        return DefaultDeathSeconds;
    }
}
