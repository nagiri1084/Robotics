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
    [SerializeField] private string robotID = "Robot_01";

    [Header("로봇 모델")]
    [SerializeField] private RobotModel robotModel;

    [Header("로봇 신호 관리자")]
    [SerializeField] private RobotSignalManager signalManager;

    [Header("ArticulationBody 제어 설정")]
    [SerializeField] private ControlType control = ControlType.PositionControl;
    [SerializeField] private float stiffness = 10000f;
    [SerializeField] private float damping = 100f;
    [SerializeField] private float forceLimit = 100f;
    [SerializeField] private float speed = 50f;
    [SerializeField] private float torque = 100f;
    [SerializeField] private float acceleration = 5f;

    [Header("Set position 설정")]
    [SerializeField] private List<float[]> savedManualModePos = new List<float[]>();
    [SerializeField] private string[] inputManualModePos;

    [Header("Target Pos 저장 및 실행")]
    [SerializeField] private Animator IKAnimator;
    [SerializeField] private RigBuilder IKRigBuilder;
    [SerializeField] private RigLayer Layer_AniIK;
    [SerializeField] private RigLayer Layer_SimulIK;

    private bool autoMode = true;
    private bool manualMode = false;

    private void Awake()
    {
        robotModel ??= GetComponent<RobotModel>();
        signalManager ??= RobotSignalManager.Instance;
    }

    private void Start()
    {
        robotID = string.IsNullOrWhiteSpace(robotID) ? gameObject.name : robotID;

        if (robotModel == null)
        {
            Debug.LogError("[RobotController] RobotModel이 필요합니다.");
            enabled = false;
            return;
        }

        robotModel.BuildJointCache();

        if (signalManager != null)
        {
            signalManager.RegisterRobotSignal(robotID, robotModel.ArticulationChain);
        }

        ConfigureJoints();

        if (inputManualModePos != null)
        {
            savedManualModePos = StringToFloatList(inputManualModePos);
        }
    }

    private void Update()
    {
        switch (signalManager?.GetMode(robotID) ?? RobotMode.Idle)
        {
            case RobotMode.Idle:
                SetManualModeActive(true);
                SetManualPos(0);
                break;
            case RobotMode.Manual:
                SetManualModeActive(true);
                break;
            case RobotMode.Auto:
                SetAutoModeActive(Layer_AniIK);
                break;
            case RobotMode.Simulate:
                SetAutoModeActive(Layer_SimulIK);
                break;
            case RobotMode.EmergencyStop:
                EmergencyStop();
                break;
        }

        if (manualMode)
        {
            WaitUntilReached();
        }
    }

    private void SetManualModeActive(bool active)
    {
        manualMode = active;
        autoMode = !active;
        Layer_AniIK.active = false;
        Layer_SimulIK.active = false;
        IKRigBuilder.enabled = false;
        IKAnimator.enabled = false;
    }

    private void SetAutoModeActive(RigLayer targetLayer)
    {
        manualMode = false;
        autoMode = true;
        Layer_AniIK.active = targetLayer == Layer_AniIK;
        Layer_SimulIK.active = targetLayer == Layer_SimulIK;
        IKRigBuilder.enabled = true;
        IKAnimator.enabled = true;
    }

    private void ConfigureJoints()
    {
        foreach (var joint in robotModel.ArticulationChain)
        {
            if (joint.name == "base_link") continue;

            var controller = joint.GetComponent<JointController>() ?? joint.gameObject.AddComponent<JointController>();
            controller.jointFriction = 10;
            controller.angularDamping = 10;

            var drive = joint.xDrive;
            drive.forceLimit = forceLimit;
            joint.xDrive = drive;
        }
    }

    public void SetJointTarget(int index, float angle)
    {
        if (robotModel.TryUpdateJointAngle(index, angle))
        {
            signalManager?.TrySetTargetAngles(robotID, robotModel.GetAllJointAngles());
            UpdateDirection(index);
        }
    }

    public void SetManualPos(int index)
    {
        if (index < 0 || index >= savedManualModePos.Count) return;
        var targetPose = savedManualModePos[index];

        for (int i = 0; i < robotModel.Joints.Count && i < targetPose.Length; i++)
        {
            SetJointTarget(i, targetPose[i]);
        }
    }

    public void EmergencyStop()
    {
        if (manualMode)
        {
            manualMode = false;
            for (int i = 0; i < robotModel.Joints.Count; i++)
            {
                robotModel.Joints[i].SyncFromPhysics();
                UpdateDirection(i);
            }
        }
        else if (autoMode)
        {
            autoMode = false;
            Layer_AniIK.active = false;
            Layer_SimulIK.active = false;
        }
    }

    private void WaitUntilReached()
    {
        for (int i = 0; i < robotModel.Joints.Count; i++)
        {
            var joint = robotModel.Joints[i];
            float current = joint.Body.xDrive.target;
            float target = Mathf.RoundToInt(joint.State.CurrentAngle);
            float diff = Mathf.Abs(current - target);

            if (diff > 1f)
            {
                UpdateDirection(i);
            }
        }
    }

    private void UpdateDirection(int index)
    {
        var joint = robotModel.Joints[index];
        var controller = joint.Body.GetComponent<JointController>();
        if (controller == null) return;

        if (controller.controltype != control)
            UpdateControlType(controller);

        float current = joint.Body.xDrive.target;
        float desired = joint.State.CurrentAngle;

        if (Mathf.Approximately(desired, current))
            controller.direction = RotationDirection.None;
        else if (desired > current)
            controller.direction = RotationDirection.Positive;
        else
            controller.direction = RotationDirection.Negative;
    }

    private List<float[]> StringToFloatList(string[] input)
    {
        var list = new List<float[]>();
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
