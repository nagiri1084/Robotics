using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections.Generic;

public class RobotUIManager : MonoBehaviour
{
    [Header("UI 연결")]
    [SerializeField] private TMP_Text txtStatus;
    [SerializeField] private string robotID = "Robot_01";

    [SerializeField] private TMP_InputField[] degreeFields;
    [SerializeField] private Slider[] jointSliders;

    [Header("모드 버튼")]
    [SerializeField] private Button btnHome;
    [SerializeField] private Button btnAuto;
    [SerializeField] private Button btnManual;
    [SerializeField] private Button btnSimul;
    [SerializeField] private Button btnStop;

    private RobotSignalManager signalManager;
    [SerializeField] private RobotController robotController;
    [SerializeField] private RobotModel robotModel;

    private readonly Dictionary<RobotMode, IModeUI> modeUI = new Dictionary<RobotMode, IModeUI>();
    private RobotMode currentMode = RobotMode.Idle;

    private interface IModeUI
    {
        RobotMode Mode { get; }
        void OnEnter();
        void OnExit();
        void Tick();
    }

    private void Awake()
    {
        robotController ??= GetComponent<RobotController>();
        robotModel ??= robotController != null ? robotController.GetComponent<RobotModel>() : null;
        signalManager = RobotSignalManager.Instance;
    }

    private void Start()
    {
        robotID = string.IsNullOrWhiteSpace(robotID) && robotController != null
            ? robotController.gameObject.name
            : robotID;

        RegisterButtons();
        BuildModeModules();
        UpdateModeUI(force: true);
    }

    private void Update()
    {
        UpdateStatusUI();
        UpdateModeUI();
    }

    private void RegisterButtons()
    {
        btnHome.onClick.AddListener(() => RequestModeChange(RobotMode.Idle));
        btnAuto.onClick.AddListener(() => RequestModeChange(RobotMode.Auto));
        btnManual.onClick.AddListener(() => RequestModeChange(RobotMode.Manual));
        btnSimul.onClick.AddListener(() => RequestModeChange(RobotMode.Simulate));
        btnStop.onClick.AddListener(() => RequestModeChange(RobotMode.EmergencyStop));

        for (int i = 0; i < jointSliders.Length; i++)
        {
            int index = i;
            jointSliders[i].onValueChanged.AddListener(val => OnSliderChanged(index, val));
        }

        for (int i = 0; i < degreeFields.Length; i++)
        {
            int index = i;
            degreeFields[i].onEndEdit.AddListener(input => OnDegreeInput(index, input));
        }
    }

    private void BuildModeModules()
    {
        modeUI.Clear();
        modeUI[RobotMode.Manual] = new ManualModeUI(this);
        modeUI[RobotMode.Auto] = new PassiveModeUI(this, RobotMode.Auto);
        modeUI[RobotMode.Simulate] = new PassiveModeUI(this, RobotMode.Simulate);
        modeUI[RobotMode.Idle] = new PassiveModeUI(this, RobotMode.Idle);
        modeUI[RobotMode.EmergencyStop] = new PassiveModeUI(this, RobotMode.EmergencyStop);
    }

    private void RequestModeChange(RobotMode mode)
    {
        if (signalManager == null) return;
        signalManager.ResetAllSignals(robotID);
        if (signalManager.TrySetMode(robotID, mode))
        {
            SwapMode(mode);
        }
    }

    private void UpdateModeUI(bool force = false)
    {
        if (signalManager == null) return;

        var modeFromSignal = signalManager.GetMode(robotID);
        if (force || modeFromSignal != currentMode)
        {
            SwapMode(modeFromSignal);
        }

        if (modeUI.TryGetValue(currentMode, out var section))
        {
            section.Tick();
        }
    }

    private void SwapMode(RobotMode nextMode)
    {
        if (currentMode == nextMode) return;

        if (modeUI.TryGetValue(currentMode, out var previous))
        {
            previous.OnExit();
        }

        currentMode = nextMode;

        if (modeUI.TryGetValue(nextMode, out var next))
        {
            next.OnEnter();
        }
    }

    private void UpdateStatusUI()
    {
        if (txtStatus != null)
        {
            txtStatus.text = $"MODE: {signalManager?.GetMode(robotID) ?? RobotMode.Idle}";
        }
    }

    private void SyncSlidersWithRobot()
    {
        if (robotModel == null || robotModel.ArticulationChain == null) return;

        for (int i = 0; i < Mathf.Min(jointSliders.Length, robotModel.ArticulationChain.Count); i++)
        {
            var joint = robotModel.ArticulationChain[i];
            float angle = joint.xDrive.target;
            float normalized = Mathf.InverseLerp(joint.xDrive.lowerLimit, joint.xDrive.upperLimit, angle);
            jointSliders[i].SetValueWithoutNotify(normalized);

            if (i < degreeFields.Length)
            {
                degreeFields[i].SetTextWithoutNotify(angle.ToString("F1"));
            }
        }
    }

    private void OnSliderChanged(int index, float value)
    {
        if (currentMode != RobotMode.Manual || robotController == null || robotModel == null) return;
        if (index < 0 || index >= robotModel.ArticulationChain.Count) return;

        var joint = robotModel.ArticulationChain[index];
        float angle = Mathf.Lerp(joint.xDrive.lowerLimit, joint.xDrive.upperLimit, value);
        robotController.SetJointTarget(index, angle);
    }

    private void OnDegreeInput(int index, string input)
    {
        if (currentMode != RobotMode.Manual || robotController == null || robotModel == null) return;
        if (index < 0 || index >= robotModel.ArticulationChain.Count) return;

        if (float.TryParse(input, out float value))
        {
            robotController.SetJointTarget(index, value);
        }
        else if (degreeFields.Length > index)
        {
            degreeFields[index].SetTextWithoutNotify(string.Empty);
        }
    }

    private void SetJointInputsInteractable(bool interactable)
    {
        foreach (var slider in jointSliders)
        {
            if (slider != null) slider.interactable = interactable;
        }

        foreach (var field in degreeFields)
        {
            if (field != null) field.interactable = interactable;
        }
    }

    private sealed class ManualModeUI : IModeUI
    {
        private readonly RobotUIManager owner;
        public RobotMode Mode => RobotMode.Manual;

        public ManualModeUI(RobotUIManager owner) => this.owner = owner;

        public void OnEnter()
        {
            owner.SetJointInputsInteractable(true);
            owner.SyncSlidersWithRobot();
        }

        public void OnExit()
        {
            owner.SetJointInputsInteractable(false);
        }

        public void Tick()
        {
            owner.SyncSlidersWithRobot();
        }
    }

    private sealed class PassiveModeUI : IModeUI
    {
        private readonly RobotUIManager owner;
        private readonly RobotMode mode;
        public RobotMode Mode => mode;

        public PassiveModeUI(RobotUIManager owner, RobotMode mode)
        {
            this.owner = owner;
            this.mode = mode;
        }

        public void OnEnter()
        {
            owner.SetJointInputsInteractable(false);
        }

        public void OnExit() { }

        public void Tick() { }
    }
}
