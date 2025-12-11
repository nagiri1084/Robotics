using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class RobotSignalManager : MonoBehaviour
{
    public static RobotSignalManager Instance { get; private set; }

    private readonly Dictionary<string, Signal> robotSignals = new Dictionary<string, Signal>();
    public IReadOnlyDictionary<string, Signal> RobotSignals => robotSignals;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public bool RegisterRobotSignal(string robotID, IEnumerable<ArticulationBody> joints)
    {
        if (string.IsNullOrWhiteSpace(robotID) || joints == null)
        {
            Debug.LogWarning("[RobotSignalManager] 잘못된 로봇 등록 요청");
            return false;
        }
        if (robotSignals.ContainsKey(robotID)) return false;

        robotSignals[robotID] = new Signal(robotID, joints.ToArray());
        Debug.Log($"[RobotSignalManager] 로봇 '{robotID}' 등록 완료");
        return true;
    }

    public bool TryGetSignal(string robotID, out Signal signal) => robotSignals.TryGetValue(robotID, out signal);

    public bool TryReplaceSignal(string robotID, Signal newSignal)
    {
        if (newSignal == null || string.IsNullOrWhiteSpace(robotID)) return false;
        robotSignals[robotID] = newSignal;
        return true;
    }

    public bool TryGetTargetAngles(string robotID, out float[] angles)
    {
        if (TryGetSignal(robotID, out var signal))
        {
            angles = signal.GetTargetAngles();
            return true;
        }
        angles = null;
        return false;
    }

    public bool TrySetTargetAngles(string robotID, float[] newAngles)
    {
        if (!TryGetSignal(robotID, out var signal)) return false;
        signal.SetTargetAngles(newAngles);
        return true;
    }

    public RobotMode GetMode(string robotID)
    {
        return TryGetSignal(robotID, out var signal) ? signal.currentMode : RobotMode.Idle;
    }

    public bool TrySetMode(string robotID, RobotMode newMode)
    {
        if (!TryGetSignal(robotID, out var signal)) return false;
        signal.currentMode = newMode;
        Debug.Log($"[RobotSignalManager] '{robotID}' 모드 변경: {newMode}");
        return true;
    }

    public void UpdateAllModeSignals(string robotID)
    {
        if (TryGetSignal(robotID, out var signal))
        {
            signal.UpdateModeFromSignal();
        }
    }

    public void ResetAllSignals(string robotID)
    {
        if (TryGetSignal(robotID, out var signal))
        {
            signal.ResetAllSignals();
        }
    }
}
