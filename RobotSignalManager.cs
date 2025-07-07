using System.Collections.Generic;
using UnityEngine;

public class RobotSignalManager : MonoBehaviour
{
    public static RobotSignalManager Instance { get; private set; }

    private Dictionary<string, Signal> robotSignalMap = new();


    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this.gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(this.gameObject);
    }

    // 로봇 등록
    public void RegisterRobotSignal(string robotID, ArticulationBody[] joint)
    {
        if (!robotSignalMap.ContainsKey(robotID))
        {
            robotSignalMap[robotID] = new Signal(robotID, joint);
            Debug.Log($"[RobotSignalManager] 로봇 '{robotID}' 등록 완료");
        }
    }

    // 신호 가져오기
    public Signal GetSignal(string robotID)
    {
        if (robotSignalMap.TryGetValue(robotID, out var signal))
        {
            return signal;
        }
        return null;
    }

    public Signal SetSignal(string robotID, Signal newSignal)
    {
        if (robotSignalMap.ContainsKey(robotID))
        {
            robotSignalMap[robotID] = newSignal;
            return newSignal;
        }
        return null;
    }

    // 각도 설정
    public void SetTargetAngles(string robotID, float[] newAngles)
    {
        var signal = GetSignal(robotID);
        if (signal != null)
        {
            signal.SetTargetAngles(newAngles);
        }
    }

    public float[] GetTargetAngles(string robotID)
    {
        var signal = GetSignal(robotID);
        var angles = new float[0];
        if (signal != null)
        {
            angles = signal.GetTargetAngles();
        }
        else
        {
            angles = null;
        }
        return angles;
    }

    // 현재 모드 가져오기
    public RobotMode GetMode(string robotID)
    {
        var signal = GetSignal(robotID);
        return signal != null ? signal.currentMode : RobotMode.Idle;
    }

    public void SetMode(string robotID, RobotMode newMode)
    {
        var signal = GetSignal(robotID);
        if (signal != null)
        {
            signal.currentMode = newMode;
        }
        Debug.Log($"[RobotSignalManager] '{robotID}' 모드 변경: {newMode}");
    }

    // 전체 신호 업데이트 (예: Update에서 호출)
    public void UpdateAllModeSignals()
    {
        foreach (var kv in robotSignalMap)
        {
            kv.Value.UpdateModeFromSignal();
        }
    }

    // 모드 전체 초기화
    public void ResetAllSignals()
    {
        foreach (var kv in robotSignalMap)
        {
            kv.Value.ResetAllSignals();
        }
    }
}
