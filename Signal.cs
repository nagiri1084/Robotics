// 신호 관리, 로봇 상태 및 각 관절의 목표 각도 관리 클래스
using UnityEngine;
using System.Collections.Generic;


[System.Serializable]
public class Angle
{
    public float angle;
    public float lowerLimit;
    public float upperLimit;

    public Angle(float angle, float lowerLimit, float upperLimit)
    {
        this.angle = Mathf.Clamp(angle, lowerLimit, upperLimit);
        this.lowerLimit = lowerLimit;
        this.upperLimit = upperLimit;
    }

    public void SetAngle(float newAngle)
    {
        angle = Mathf.Clamp(newAngle, lowerLimit, upperLimit);
    }

    public float GetAngle()
    {
        return angle;
    }

}

public enum RobotMode { Idle, Manual, Auto, Simulate, EmergencyStop }

[System.Serializable]
public class Signal
{
    public string robotID;
    public RobotMode currentMode = RobotMode.Idle;

    public bool signalHome = false;
    public bool signalAutoMode = false;
    public bool signalManualMode = false;
    public bool signalSimulateMode = false;
    public bool signalEmergencyStop = false;

    public List<Angle> jointTargetAngles = new List<Angle>();

    public Signal(string id, ArticulationBody[] joint)
    {
        robotID = id;
        for (int i = 0; i < joint.Length; i++)
        {
            jointTargetAngles.Add(new Angle(joint[i].xDrive.target, joint[i].xDrive.lowerLimit, joint[i].xDrive.upperLimit)); // 기본 제한
        }
    }

    public void ResetAllSignals()
    {
        signalHome = false;
        signalAutoMode = false;
        signalManualMode = false;
        signalSimulateMode = false;
        signalEmergencyStop = false;
        currentMode = RobotMode.Idle;
    }

    public void UpdateModeFromSignal()
    {
        if (signalEmergencyStop)
            currentMode = RobotMode.EmergencyStop;
        else if (signalAutoMode)
            currentMode = RobotMode.Auto;
        else if (signalManualMode)
            currentMode = RobotMode.Manual;
        else if (signalSimulateMode)
            currentMode = RobotMode.Simulate;
        else
            currentMode = RobotMode.Idle;
    }

    public bool HasAnyActive()
    {
        return signalHome || signalAutoMode || signalManualMode || signalSimulateMode || signalEmergencyStop;
    }

    public void SetTargetAngles(float[] newAngles)
    {
        for (int i = 0; i < Mathf.Min(jointTargetAngles.Count, newAngles.Length); i++)
        {
            jointTargetAngles[i].SetAngle(newAngles[i]);
        }
    }

    public float[] GetTargetAngles()
    {
        float[] result = new float[jointTargetAngles.Count];
        for (int i = 0; i < jointTargetAngles.Count; i++)
        {
            result[i] = jointTargetAngles[i].angle;
        }
        return result;
    }
}
