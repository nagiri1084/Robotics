using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Reflection;

public class RobotUIManager : MonoBehaviour
{
    [Header("UI 연결")]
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

    private RobotSignalManager signalManager;
    public RobotController robotController;
    public RobotModel robotModel;

    void Start()
    {
        robotID = robotController.gameObject.name;
        signalManager = RobotSignalManager.Instance;

        // 버튼 이벤트 연결
        btnHome.onClick.AddListener(() => signalManager.ResetAllSignals(robotID));
        btnHome.onClick.AddListener(() => signalManager.SetMode(robotID, RobotMode.Idle));
        btnAuto.onClick.AddListener(() => signalManager.ResetAllSignals(robotID));
        btnAuto.onClick.AddListener(() => signalManager.SetMode(robotID, RobotMode.Auto));
        btnManual.onClick.AddListener(() => signalManager.ResetAllSignals(robotID));
        btnManual.onClick.AddListener(() => signalManager.SetMode(robotID, RobotMode.Manual));
        btnSimul.onClick.AddListener(() => signalManager.ResetAllSignals(robotID));
        btnSimul.onClick.AddListener(() => signalManager.SetMode(robotID, RobotMode.Simulate));
        btnStop.onClick.AddListener(() => signalManager.ResetAllSignals(robotID));
        btnStop.onClick.AddListener(() => signalManager.SetMode(robotID, RobotMode.EmergencyStop));

        // 슬라이더 이벤트 연결 (수동 모드일 때만 반영됨)
        for (int i = 0; i < jointSliders.Length; i++)
        {
            int index = i;
            jointSliders[i].onValueChanged.AddListener((val) => OnSliderChanged(index, val));
        }

        // 입력 필드 이벤트 연결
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

            // 슬라이더 값 갱신
            float normalized = Mathf.InverseLerp(joint.xDrive.lowerLimit, joint.xDrive.upperLimit, angle);
            jointSliders[i].SetValueWithoutNotify(normalized);

            /*
            // 텍스트 갱신
            degreeFields[i].SetTextWithoutNotify(angle.ToString("F1"));
            degreeFields[i].SetTextWithoutNotify(signalManager.GetSignal(robotID).jointTargetAngles[i].GetAngle().ToString("F1"));
            */
        }
    }

    private void OnSliderChanged(int index, float value)
    {
        if (signalManager.GetMode(robotID) != RobotMode.Manual || robotController == null)
            return;

        var joint = robotModel.articulationChain[index];
        float angle = Mathf.Lerp(joint.xDrive.lowerLimit, joint.xDrive.upperLimit, value);
        robotController.SetJointTarget(index, angle); // RobotController에 전달
    }

    private void OnDegreeInput(int index, string input)
    {
        if (signalManager.GetMode(robotID) != RobotMode.Manual || robotController == null)
            return;

        if (float.TryParse(input, out float value))
        {
            var realjoint = signalManager.GetSignal(robotID).jointTargetAngles[index]; // real 로봇 joint
            realjoint.SetAngle(value); 
            robotController.SetJointTarget(index, value);// unity 로봇 joint
        }
    }
}