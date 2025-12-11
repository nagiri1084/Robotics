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
    [Header("�κ� ���� ID")]
    public string robotID = "Robot_01";

    [Header("�κ� ��")]
    public RobotModel robotModel;

    [Header("�κ� ��ȣ ������")]
    public RobotSignalManager signalManager;

    [Header("ArticulationBody ���� ����")]
    public ControlType control = ControlType.PositionControl;
    public float stiffness = 10000f;
    public float damping = 100f;
    public float forceLimit = 100f;
    public float speed = 50f;
    public float torque = 100f;
    public float acceleration = 5f;

    [Header("Set position ����")]
    public List<float[]> savedManualModePos = new List<float[]>();
    public string[] inputManualModePos;

    [Header("Target Pos ���� �� ����")]
    public Animator IKAnimator;
    public RigBuilder IKRigBuilder;
    public RigLayer Layer_AniIK;
    public RigLayer Layer_SimulIK;
    private RobotMode? _lastMode;

    private RobotMode CurrentMode => signalManager.GetMode(robotID);
    private bool IsManualMode => CurrentMode == RobotMode.Manual;

    void Start()
    {
        robotID = this.gameObject.name;
        signalManager = RobotSignalManager.Instance;

        if (robotModel == null)
            robotModel = FindObjectOfType<RobotModel>();

        signalManager.RegisterRobotSignal(robotID, robotModel.articulationChain);
        robotModel.InitializeJointStates();

        ConfigureJoints();

        if (inputManualModePos != null)
            savedManualModePos = StringTofloatList(inputManualModePos);
    }

    private void ConfigureJoints()
    {
        foreach (ArticulationBody joint in robotModel.articulationChain)
        {
            if (joint.name == "base_link") continue;

            var jointController = joint.GetComponent<JointController>();
            if (jointController == null)
            {
                jointController = joint.gameObject.AddComponent<JointController>();
            }

            jointController.controller = this;
            jointController.controltype = control;
            jointController.speed = speed;
            jointController.torque = torque;
            jointController.acceleration = acceleration;

            joint.jointFriction = 10;
            joint.angularDamping = 10;
            var drive = joint.xDrive;
            drive.forceLimit = forceLimit;
            joint.xDrive = drive;
        }
    }

    void Update()
    {
        var mode = CurrentMode;
        if (_lastMode != mode)
        {
            ApplyMode(mode);
            _lastMode = mode;
        }

        if (IsManualMode)
        {
            WaitUntilReached();
        }
    }

    private void ApplyMode(RobotMode mode)
    {
        switch (mode)
        {
            case RobotMode.Idle:
                ActivateRig(false, false);
                SetManualPos(0);
                break;
            case RobotMode.Manual:
                ActivateRig(false, false);
                break;
            case RobotMode.Auto:
                ActivateRig(true, false);
                break;
            case RobotMode.Simulate:
                ActivateRig(false, true);
                break;
            case RobotMode.EmergencyStop:
                EmergencyStop(_lastMode);
                break;
            default:
                break;
        }
    }

    private void ActivateRig(bool enableAnimationIK, bool enableSimulationIK)
    {
        Layer_AniIK.active = enableAnimationIK;
        Layer_SimulIK.active = enableSimulationIK;
        bool enableIKSystems = enableAnimationIK || enableSimulationIK;
        IKRigBuilder.enabled = enableIKSystems;
        IKAnimator.enabled = enableIKSystems;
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

    public void EmergencyStop(RobotMode? previousMode)
    {
        if (previousMode == RobotMode.Manual)
        {
            for (int i = 0; i < robotModel.articulationChain.Length; i++)
            {
                float currentAngle = robotModel.articulationChain[i].jointPosition[0] * Mathf.Rad2Deg;
                robotModel.UpdateJointAngle(robotModel.articulationChain[i].name, currentAngle);
                UpdateDirection(i);
            }
        }
        else if (previousMode == RobotMode.Auto || previousMode == RobotMode.Simulate)
        {
            ActivateRig(false, false);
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