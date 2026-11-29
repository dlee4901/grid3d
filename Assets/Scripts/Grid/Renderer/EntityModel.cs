using UnityEngine;

public class EntityModel : LoggableBehaviour
{
    public enum Pose { Idle, Moving, Casting }

    public const string MovingParameter = "Moving";
    public const string CastingParameter = "Casting";

    private const float ActionBlendSeconds = 0.05f;
    private const float StepsPerRunCycle = 4f;
    private static readonly int RunHash = Animator.StringToHash("Run");
    private static readonly int MovingHash = Animator.StringToHash(MovingParameter);
    private static readonly int CastingHash = Animator.StringToHash(CastingParameter);

    [SerializeField] private Animator _animator;

    private float _runCycleSeconds;

    public void SetPose(Pose pose, float secondsPerStep)
    {
        if (!isActiveAndEnabled) return;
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
        if (_animator.GetCurrentAnimatorStateInfo(0).shortNameHash == RunHash) return ClipSeconds(_animator.GetCurrentAnimatorClipInfo(0));
        if (_animator.GetNextAnimatorStateInfo(0).shortNameHash == RunHash) return ClipSeconds(_animator.GetNextAnimatorClipInfo(0));
        return 0f;
    }

    private static float ClipSeconds(AnimatorClipInfo[] clips)
    {
        if (clips.Length == 0) return 0f;
        return clips[0].clip.length;
    }

    private int _actionHash;
    private int _actionFrame;

    public bool IsActing
    {
        get
        {
            if (_actionHash == 0 || !isActiveAndEnabled) return false;
            if (Time.frameCount <= _actionFrame + 1) return true;
            if (_animator.GetCurrentAnimatorStateInfo(0).shortNameHash == _actionHash) return true;
            if (_animator.GetNextAnimatorStateInfo(0).shortNameHash == _actionHash) return true;
            _actionHash = 0;
            return false;
        }
    }

    public void Play(CasterAction action)
    {
        if (action == CasterAction.None || !isActiveAndEnabled) return;
        var state = action.ToString();
        _actionHash = Animator.StringToHash(state);
        _actionFrame = Time.frameCount;
        _animator.CrossFadeInFixedTime(state, ActionBlendSeconds);
    }
}
