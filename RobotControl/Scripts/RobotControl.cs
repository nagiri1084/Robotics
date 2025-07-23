using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Robotics.Arti.Control;
using UnityEngine.Animations.Rigging;
using static UnityEngine.GraphicsBuffer;
using System.Linq;
using System;

namespace Unity.Robotics.Robot.Control
{
    [DefaultExecutionOrder(-98)]
    public class RobotControl : MonoBehaviour
    {
        //public enum CurrentMode { Idle, Manual, Auto, Simulate, EmergencyStop };
        //public CurrentMode currentMode = CurrentMode.Auto;

        [Header("Initial ID")]
        public string robotID = "Robot_01";

        [Header("Signal Manager")]
        public SignalManager signalManager;

        [Header("IKRigging Mode Control")]
        public Animator animator;
        public RigBuilder rigBuilder;

        [Header("Arti Angle Control")]
        public RobotModel robotModel; 

        [Header("Set position Control")]
        public List<float[]> setPosList = new List<float[]>();
        public string[] inputSetPos;

        private void Awake()
        {
            robotID = this.gameObject.name;
            signalManager = SignalManager.Instance;
            SignalManager.Instance.RegisterRobotSignal(robotID, robotModel.articulationChain);
        }

        private void OnEnable()
        {
            if (SignalManager.Instance != null)
            {
                SignalManager.Instance.OnModeChanged += HandleModeChange;
                SignalManager.Instance.OnTargetAnglesChanged += HandleTargetAnglesChange;
            }
        }

        private void OnDisable()
        {
            if (SignalManager.Instance != null)
            {
                SignalManager.Instance.OnModeChanged -= HandleModeChange;
                SignalManager.Instance.OnTargetAnglesChanged -= HandleTargetAnglesChange;
            }
        }

        private void HandleModeChange(string id, RobotMode mode)
        {
            if (id != robotID) return;

            // Unity In <- SignalManager
            switch (mode)
            {
                case RobotMode.Idle:
                    rigBuilder.layers[0].active = false;
                    rigBuilder.layers[1].active = false;
                    rigBuilder.enabled = false;
                    animator.enabled = false;
                    SetPosition(0);
                    break;
                case RobotMode.Manual:
                    rigBuilder.layers[0].active = false;
                    rigBuilder.layers[1].active = false;
                    rigBuilder.enabled = false;
                    animator.enabled = false;
                    //robotModel.UpdateJointAngle();
                    //signalManager.SetTargetAngles(robotID, robotModel.targetAngle);
                    break;
                case RobotMode.Auto:
                    rigBuilder.layers[0].active = true;
                    rigBuilder.layers[1].active = false;
                    rigBuilder.enabled = true;
                    animator.enabled = true;
                    break;
                case RobotMode.Simulate:
                    rigBuilder.layers[0].active = false;
                    rigBuilder.layers[1].active = true;
                    rigBuilder.enabled = true;
                    animator.enabled = true;
                    break;
                case RobotMode.EmergencyStop:
                    EmergencyStop();
                    break;
                default:
                    break;
            }

            Debug.Log($"[{robotID}] Mode changed to {mode}");
            // 필요한 경우: 자동 동작 시작 등
        }

        private void HandleTargetAnglesChange(string id, float[] angles)
        {
            if (id != robotID) return;

            robotModel.targetAngle = angles;
            robotModel.UpdateJointAngle();
            Debug.Log($"[{robotID}] Target angles updated: {string.Join(", ", angles)}");
        }

        // Start is called before the first frame update
        void Start()
        {

            // Set Position Control
            if (inputSetPos != null)
                setPosList = StringTofloatList(inputSetPos);
        }

        public void SetPosition(int index)
        {
            if (index < 0 || index >= setPosList.Count) return;

            for (int i = 0; i < robotModel.targetAngle.Length; i++)
            {
                robotModel.targetAngle[i] = setPosList[index][i];
            }
            robotModel.UpdateJointAngle();
        }

        public void EmergencyStop()
        {
            if (signalManager.GetMode(robotID) != RobotMode.Auto)
            {
                for (int i = 0; i < robotModel.targetAngle.Length; i++)
                {
                    float currentAngle = robotModel.articulationChain[i].jointPosition[0] * Mathf.Rad2Deg;
                    robotModel.targetAngle[i] = currentAngle;
                }
            }
            if (signalManager.GetMode(robotID) != RobotMode.Manual)
            {
                foreach (var layer in rigBuilder.layers)
                {
                    layer.active = false;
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