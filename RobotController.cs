using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;
using System.Collections.Generic;
using UnityEngine.Animations.Rigging;

public enum RotationDirection { None = 0, Positive = 1, Negative = -1 };
public enum ControlType { PositionControl };

public class RobotController : MonoBehaviour
{
    [Header("로봇 고유 ID")]
    public string robotID = "Robot_01";

    [Header("로봇 모델")]
    public RobotModel robotModel;

    [Header("로봇 신호 관리자")]
    public RobotSignalManager signalManager;

    [Header("ArticulationBody 제어 설정")]
    public ControlType control = ControlType.PositionControl;
    public float stiffness = 10000f;
    public float damping = 100f;
    public float forceLimit = 100f;
    public float speed = 50f;
    public float torque = 100f;
    public float acceleration = 5f;

    [Header("Set position 설정")]
    public List<float[]> savedManualModePos = new List<float[]>();
    public string[] inputManualModePos;

    [Header("Target Pos 저장 및 실행")]
    public Animator IKAnimator;
    public RigBuilder IKRigBuilder;
    private RigLayer Layer_AniIK;
    private RigLayer Layer_SimulIK;
    private bool autoMode = true;
    private bool manualMode = false;

    void Start()
    {
        robotID = this.gameObject.name;
        // 로봇 등록
        signalManager = RobotSignalManager.Instance;
        signalManager.RegisterRobotSignal(robotID, robotModel.articulationChain);

        Layer_AniIK = IKRigBuilder.layers[0];
        Layer_SimulIK = IKRigBuilder.layers[1];

        if (robotModel == null)
            robotModel = FindObjectOfType<RobotModel>();

        robotModel.InitializeJointStates();

        foreach (ArticulationBody joint in robotModel.articulationChain)
        {
            if (joint.name == "base_link") continue;

            joint.gameObject.AddComponent<JointController>();
            joint.jointFriction = 10;
            joint.angularDamping = 10;
            var drive = joint.xDrive;
            drive.forceLimit = forceLimit;
            joint.xDrive = drive;
        }

        if (inputManualModePos != null)
            savedManualModePos = StringTofloatList(inputManualModePos);
    }

    void Update()
    {
        switch (signalManager.GetMode(robotID))
        {
            case RobotMode.Idle:
                manualMode = true;
                autoMode = false;
                Layer_AniIK.active = false;
                Layer_SimulIK.active = false;
                IKRigBuilder.enabled = false;
                IKAnimator.enabled = false;
                SetManualPos(0);
                break;
            case RobotMode.Manual:
                manualMode = true;
                autoMode = false;
                Layer_AniIK.active = false;
                Layer_SimulIK.active = false;
                IKRigBuilder.enabled = false;
                IKAnimator.enabled = false;
                break;
            case RobotMode.Auto:
                manualMode = false;
                autoMode = true;
                Layer_AniIK.active = true;
                Layer_SimulIK.active = false;
                IKRigBuilder.enabled = true;
                IKAnimator.enabled = true;
                break;
            case RobotMode.Simulate:
                manualMode = false;
                autoMode = true;
                Layer_AniIK.active = false;
                Layer_SimulIK.active = true;
                IKRigBuilder.enabled = true;
                IKAnimator.enabled = true;
                break;
            case RobotMode.EmergencyStop:
                EmergencyStop();
                break;
            default:
                break;
        }

        if (manualMode)
        {
            WaitUntilReached();
        }
    }

    public void SetJointTarget(int index, float angle)
    {
        if (index < 0 || index >= robotModel.articulationChain.Length) return;

        var joint = robotModel.articulationChain[index];
        angle = Mathf.Clamp(angle, joint.xDrive.lowerLimit, joint.xDrive.upperLimit);

        var drive = joint.xDrive;
        drive.target = angle;
        joint.xDrive = drive;

        robotModel.jointStates[index].currentAngle = angle;
        signalManager.SetTargetAngles(robotID, robotModel.GetAllJointAngles());
    }

    public void SetManualPos(int index)
    {
        if (index < 0 || index >= savedManualModePos.Count) return;

        for (int i = 0; i < robotModel.articulationChain.Length && i < savedManualModePos[index].Length; i++)
        {
            SetJointTarget(i, savedManualModePos[index][i]);
        }
    }

    public void EmergencyStop()
    {
        if (manualMode)
        {
            manualMode = false;
            for (int i = 0; i < robotModel.articulationChain.Length; i++)
            {
                float currentAngle = robotModel.articulationChain[i].jointPosition[0] * Mathf.Rad2Deg;
                robotModel.UpdateJointAngle(robotModel.articulationChain[i].name, currentAngle);
                UpdateDirection(i);
            }
        }
        else if (autoMode)
        {
            autoMode = false; // 자동 모드 해제
            Layer_AniIK.active = false; // IK 타겟 비활성화
            Layer_SimulIK.active = false; // IK 시뮬레이션 타겟 비활성화
        }
    }

    private void WaitUntilReached()
    {
        for (int i = 0; i < robotModel.articulationChain.Length; i++)
        {
            float current = robotModel.articulationChain[i].xDrive.target;
            float target = Mathf.RoundToInt(robotModel.jointStates[i].currentAngle);
            float diff = Mathf.Abs(current - target);

            if (diff > 1f)
            {
                UpdateDirection(i);
            }
        }
    }

    private void UpdateDirection(int index)
    {
        var joint = robotModel.articulationChain[index];
        var controller = joint.GetComponent<JointController>();

        if (controller.controltype != control)
            UpdateControlType(controller);

        float current = joint.xDrive.target;
        float desired = robotModel.jointStates[index].currentAngle;

        if (Mathf.Approximately(desired, current))
            controller.direction = RotationDirection.None;
        else if (desired > current)
            controller.direction = RotationDirection.Positive;
        else
            controller.direction = RotationDirection.Negative;
    }

    private List<float[]> StringTofloatList(string[] input)
    {
        List<float[]> list = new List<float[]>();
        foreach (string line in input)
        {
            string[] values = line.Split(',');
            float[] arr = new float[values.Length];
            for (int i = 0; i < values.Length; i++)
                arr[i] = float.TryParse(values[i], out float val) ? val : 0f;
            list.Add(arr);
        }
        return list;
    }

    public void UpdateControlType(JointController joint)
    {
        joint.controltype = control;
        if (control == ControlType.PositionControl)
        {
            var drive = joint.joint.xDrive;
            drive.stiffness = stiffness;
            drive.damping = damping;
            joint.joint.xDrive = drive;
        }
    }
}