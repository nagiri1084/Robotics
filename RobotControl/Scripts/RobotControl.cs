using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Robotics.Arti.Control;
using UnityEngine.Animations.Rigging;
using static UnityEngine.GraphicsBuffer;
using System.Linq;

namespace Unity.Robotics.Robot.Control
{
    public class RobotControl : MonoBehaviour
    {
        public enum CurrentMode { Idle, Manual, Auto, Simulate, EmergencyStop };
        public CurrentMode currentMode = CurrentMode.Auto;

        [Header("Initial ID")]
        public string robotID = "Robot_01";

        [Header("Signal Manager")]
        public SignalManager signalManager;

        [Header("Set position Control")]
        public List<float[]> setPosList = new List<float[]>();
        public string[] inputSetPos;

        [Header("IKRigging Mode Control")]
        public Animator IKAnimator;
        public RigBuilder IKRigBuilder;

        [Header("Arti Angle Control")]
        public ArticulationBody[] articulationChain;
        public float[] targetAngle = null;

        public ControlType control = ControlType.PositionControl;
        public float stiffness;
        public float damping;
        public float forceLimit;
        public float speed = 5f; // Units: degree/s
        public float torque = 100f; // Units: Nm or N
        public float acceleration = 5f;// Units: m/s^2 / degree/s^2

        // Start is called before the first frame update
        void Start()
        {
            // RobotID Registration
            robotID = this.gameObject.name;
            signalManager = SignalManager.Instance;
            signalManager.RegisterRobotSignal(robotID, articulationChain);

            // ArticulationBody Setup
            articulationChain = this.GetComponentsInChildren<ArticulationBody>().Skip(1).ToArray();
            int defDyanmicVal = 10;
            targetAngle = new float[articulationChain.Length];

            for (int i = 0; i < articulationChain.Length; i++)
            {
                ArticulationBody joint = articulationChain[i];
                joint.jointFriction = defDyanmicVal;
                joint.angularDamping = defDyanmicVal;
                ArticulationDrive currentDrive = joint.xDrive;
                currentDrive.forceLimit = forceLimit;
                joint.xDrive = currentDrive;

                targetAngle[i] = articulationChain[i].xDrive.target;
                Debug.Log($"[RobotControl] {robotID} - Joint {i} Initial Angle: {targetAngle[i]} degrees");
            }

            // Set Position Control
            if (inputSetPos != null)
                setPosList = StringTofloatList(inputSetPos);
        }

        // Update is called once per frame
        void Update()
        {
            // Unity In <- SignalManager
            switch (signalManager.GetMode(robotID))
            {
                case RobotMode.Idle:
                    IKRigBuilder.enabled = false;
                    IKAnimator.enabled = false;
                    SetPosition(0);
                    break;
                case RobotMode.Manual:
                    IKRigBuilder.enabled = false;
                    IKAnimator.enabled = false;
                    UpdateAngle();
                    break;
                case RobotMode.Auto:
                    IKRigBuilder.enabled = true;
                    IKAnimator.enabled = true;
                    break;
                case RobotMode.Simulate:
                    IKRigBuilder.enabled = true;
                    IKAnimator.enabled = true;
                    break;
                case RobotMode.EmergencyStop:
                    EmergencyStop();
                    break;
                default:
                    break;
            }

            // Unity to -> SignalManager
            switch (currentMode)
            {
                case CurrentMode.Idle:
                    signalManager.SetMode(robotID, RobotMode.Idle);
                    break;
                case CurrentMode.Manual:
                    signalManager.SetMode(robotID, RobotMode.Manual);
                    break;
                case CurrentMode.Auto:
                    signalManager.SetMode(robotID, RobotMode.Auto);
                    break;
                case CurrentMode.Simulate:
                    signalManager.SetMode(robotID, RobotMode.Simulate);
                    break;
                case CurrentMode.EmergencyStop:
                    signalManager.SetMode(robotID, RobotMode.EmergencyStop);
                    break;

            }
        }
        public void SetPosition(int index)
        {
            if (index < 0 || index >= setPosList.Count) return;

            for (int i = 0; i < targetAngle.Length; i++)
            {
                targetAngle[i] = setPosList[index][i];
            }
            UpdateAngle();
        }

        public void EmergencyStop()
        {
            if (signalManager.GetMode(robotID) != RobotMode.Auto)
            {
                for (int i = 0; i < targetAngle.Length; i++)
                {
                    float currentAngle = articulationChain[i].jointPosition[0] * Mathf.Rad2Deg;
                    targetAngle[i] = currentAngle;
                }
            }
            if (signalManager.GetMode(robotID) != RobotMode.Manual)
            {
                foreach (var layer in IKRigBuilder.layers)
                {
                    layer.active = false;
                }
            }
        }

        private void UpdateAngle()
        {
            for (int i = 0; i < targetAngle.Length; i++) {
                float current = articulationChain[i].xDrive.target;
                float target = Mathf.RoundToInt(targetAngle[i]);
                float diff = Mathf.Abs(current - target);

                if(diff > 1f)
                {
                    // Update the target angle for the articulation body
                    ArticulationBody joint = articulationChain[i];
                    ArticulationDrive drive = joint.xDrive;
                    drive.target = target;
                    joint.xDrive = drive;
                }
            }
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
    }
}