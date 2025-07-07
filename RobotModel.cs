//로봇 부품 및 조인트 상태 관리 스크립트
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Animations.Rigging;

[System.Serializable]
public class JointState
{
    public string jointName;
    public float currentAngle;
    public float lowerLimit;
    public float upperLimit;

    public JointState(string name, float current, float lower, float upper)
    {
        jointName = name;
        currentAngle = current;
        lowerLimit = lower;
        upperLimit = upper;
    }

    public void SetAngle(float angle)
    {
        currentAngle = Mathf.Clamp(angle, lowerLimit, upperLimit);
    }
}


    public class RobotModel : MonoBehaviour
{
    [Header("로봇 조인트 목록")]
    public ArticulationBody[] articulationChain;
    public List<JointState> jointStates = new List<JointState>();

    void Awake()
    {
        InitializeJointStates();
    }

    // 로봇 조인트 정보 초기화
    public void InitializeJointStates()
    {
        jointStates.Clear();
        articulationChain = GetComponentsInChildren<ArticulationBody>();
        articulationChain = articulationChain.Where(j => j.name != "base_link").ToArray();

        foreach (var joint in articulationChain)
        {
            var drive = joint.xDrive;
            jointStates.Add(new JointState(
                joint.name,
                drive.target,
                drive.lowerLimit,
                drive.upperLimit
            ));
        }
    }

    // 특정 joint 상태 반환
    public JointState GetJointState(string name)
    {
        return jointStates.Find(j => j.jointName == name);
    }

    public void UpdateJointAngle(string jointName, float newAngle)
    {
        var joint = articulationChain.FirstOrDefault(j => j.name == jointName);
        if (joint == null) return;

        var drive = joint.xDrive;
        newAngle = Mathf.Clamp(newAngle, drive.lowerLimit, drive.upperLimit);
        drive.target = newAngle;
        joint.xDrive = drive;

        var jointState = GetJointState(jointName);
        if (jointState != null)
        {
            jointState.currentAngle = newAngle;
        }
    }

    public float[] GetAllJointAngles()
    {
        float[] angles = new float[jointStates.Count];
        for (int i = 0; i < jointStates.Count; i++)
        {
            angles[i] = jointStates[i].currentAngle;
        }
        return angles;
    }
}