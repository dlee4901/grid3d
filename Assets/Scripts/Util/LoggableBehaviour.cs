using UnityEngine;

public abstract class LoggableBehaviour : MonoBehaviour
{
    [SerializeField] protected bool _debug;
    private string _logPrefix;

    private string LogPrefix => _logPrefix ??= $"[{GetType().Name}:{name}] ";

    protected void Log(string message)
    {
        if (!_debug) return;
        Debug.Log(LogPrefix + message);
    }

    protected void LogWarning(string message)
    {
        if (!_debug) return;
        Debug.LogWarning(LogPrefix + message);
    }

    protected void LogError(string message)
    {
        Debug.LogError(LogPrefix + message);
    }

    protected void LogException(System.Exception ex)
    {
        Debug.LogException(ex, this);
    }
}
