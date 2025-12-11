using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Reflection;

public class RobotUIManager : MonoBehaviour
{
    [Header("UI ")]
    public TMP_Text txtStatus;
    public string robotID = "Robot_01";

    public TMP_InputField[] degreeFields;
    public Slider[] jointSliders;

    public Button btnHome;
    public Button btnAuto;
    public Button btnManual;
    public Button btnSimul;
    public Button btnStop;

    public bool isSliderChanged = false;

    [Header("Mode routing")]
    [SerializeField] private ModeSignalBus modeSignalBus;

    private RobotSignalManager signalManager;
    public RobotController robotController;
    public RobotModel robotModel;

    void Start()
    {
        robotID = robotController.gameObject.name;
        signalManager = RobotSignalManager.Instance;

        if (modeSignalBus == null)
        {
            modeSignalBus = GetComponent<ModeSignalBus>();
        }
        if (modeSignalBus != null)
        {
            modeSignalBus.Initialize(robotID, signalManager);
        }

        // ư ̺Ʈ
        btnHome.onClick.AddListener(() => RequestMode(RobotMode.Idle, nameof(btnHome)));
        btnAuto.onClick.AddListener(() => RequestMode(RobotMode.Auto, nameof(btnAuto)));
        btnManual.onClick.AddListener(() => RequestMode(RobotMode.Manual, nameof(btnManual)));
        btnSimul.onClick.AddListener(() => RequestMode(RobotMode.Simulate, nameof(btnSimul)));
        btnStop.onClick.AddListener(() => RequestMode(RobotMode.EmergencyStop, nameof(btnStop)));

        // ̴ ̺Ʈ  (   ݿ)
        for (int i = 0; i < jointSliders.Length; i++)
        {
            int index = i;
            jointSliders[i].onValueChanged.AddListener((val) => OnSliderChanged(index, val));
        }

        // Է ʵ ̺Ʈ
        //for (int i = 0; i < degreeFields.Length; i++)
        //{
        //    int index = i;
        //    degreeFields[i].onEndEdit.AddListener((input) => OnDegreeInput(index, input));
        //}
    }

    void Update()
    {
        UpdateStatusUI();

        if (signalManager.GetMode(robotID) == RobotMode.Manual)
            UpdateJointUI();
    }

    private void UpdateStatusUI()
    {
        txtStatus.text = $"MODE: {signalManager.GetMode(robotID)}";
    }

    private void UpdateJointUI()
    {
        if (robotController == null || robotModel.articulationChain == null) return;

        for (int i = 0; i < Mathf.Min(jointSliders.Length, robotModel.articulationChain.Length); i++)
        {
            var joint = robotModel.articulationChain[i];
            float angle = joint.xDrive.target;

            // ̴
            float normalized = Mathf.InverseLerp(joint.xDrive.lowerLimit, joint.xDrive.upperLimit, angle);
            jointSliders[i].SetValueWithoutNotify(normalized);

            /*
            // ؽƮ
            degreeFields[i].SetTextWithoutNotify(angle.ToString("F1"));
            degreeFields[i].SetTextWithoutNotify(signalManager.GetSignal(robotID).jointTargetAngles[i].GetAngle().ToString("F1"));
            */
        }
    }

    private void RequestMode(RobotMode mode, string sourceName)
    {
        if (modeSignalBus != null)
        {
            modeSignalBus.RequestMode(mode, sourceName);
        }
        else if (signalManager != null)
        {
            signalManager.ResetAllSignals(robotID);
            signalManager.SetMode(robotID, mode);
        }
    }

    private void OnSliderChanged(int index, float value)
    {
        if (signalManager.GetMode(robotID) != RobotMode.Manual || robotController == null)
            return;

        var joint = robotModel.articulationChain[index];
        float angle = Mathf.Lerp(joint.xDrive.lowerLimit, joint.xDrive.upperLimit, value);
        robotController.SetJointTarget(index, angle); // RobotController
    }

    private void OnDegreeInput(int index, string input)
    {
        if (signalManager.GetMode(robotID) != RobotMode.Manual || robotController == null)
            return;

        if (float.TryParse(input, out float value))
        {
            var realjoint = signalManager.GetSignal(robotID).jointTargetAngles[index]; // real κ joint
            realjoint.SetAngle(value);
            robotController.SetJointTarget(index, value);// unity κ joint
        }
    }
}
