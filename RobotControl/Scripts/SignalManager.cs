using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class RobotSignalEntry
{
    public Signal signal;
    public RobotMode currentMode;
}

[DefaultExecutionOrder(-100)]
public class SignalManager : MonoBehaviour
{
    public static SignalManager Instance { get; private set; }

    // Inspector에서 보이고 수정 가능한 리스트
    [SerializeField]
    private List<RobotSignalEntry> robotSignals = new List<RobotSignalEntry>();
    public IReadOnlyList<RobotSignalEntry> RobotSignals => robotSignals;

    // 런타임에서 빠르게 접근 가능한 Dictionary
    private Dictionary<string, Signal> signalMap = new Dictionary<string, Signal>();

    public event Action<string, RobotMode> OnModeChanged;
    public event Action<string, float[]> OnTargetAnglesChanged;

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

    private void Update()
    {
        foreach (var entry in robotSignals)
        {
            // 로봇 Mode 신호 업데이트
            var signal = entry.signal;
            var selectedMode = signal.currentMode;
            if(selectedMode != entry.currentMode)
            {
                entry.currentMode = selectedMode;
                OnModeChanged?.Invoke(signal.robotID, selectedMode);
            }

            if (selectedMode == RobotMode.Manual)
            {
                // 목표 각도 신호 업데이트
                var targetAngles = signal.GetTargetAngles();
                if (targetAngles != null && targetAngles.Length > 0)
                {
                    OnTargetAnglesChanged?.Invoke(signal.robotID, targetAngles);
                }
            }
        }
    }

    // 로봇 등록
    public void RegisterRobotSignal(string robotID, ArticulationBody[] joint)
    {
        if (!signalMap.ContainsKey(robotID))
        {
            signalMap[robotID] = new Signal(robotID, joint);
            robotSignals.Add(new RobotSignalEntry { signal = signalMap[robotID], currentMode = RobotMode.Idle });
            Debug.Log($"[RobotSignalManager] 로봇 '{robotID}' 등록 완료");
        }
    }

    // 신호 가져오기
    public Signal GetSignal(string robotID)
    {
        if (signalMap.TryGetValue(robotID, out var signal))
        {
            return signal;
        }
        return null;
    }

    public Signal SetSignal(string robotID, Signal newSignal)
    {
        if (signalMap.ContainsKey(robotID))
        {
            signalMap[robotID] = newSignal;
            return newSignal;
        }
        return null;
    }

    // 각도 설정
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

    public void SetTargetAngles(string robotID, float[] newAngles)
    {
        var signal = GetSignal(robotID);
        if (signal != null)
        {
            signal.SetTargetAngles(newAngles);
            OnTargetAnglesChanged?.Invoke(robotID, newAngles);
        }
        Debug.Log($"[SignalManager] 로봇 '{robotID}'의 목표 각도 설정: {string.Join(", ", newAngles)}");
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
            OnModeChanged?.Invoke(robotID, newMode);
        }
    }
}
