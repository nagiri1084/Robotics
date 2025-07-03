using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;
using System.Collections.Generic;
using System.Collections;
using static UnityEngine.GraphicsBuffer;
using UnityEngine.Animations.Rigging;

namespace Unity.Robotics.Casting.Project
{
    public enum RotationDirection { None = 0, Positive = 1, Negative = -1 };
    public enum ControlType { PositionControl };

    public class RobotController : MonoBehaviour
    {
        [Header("조인트 설정")]
        [HideInInspector]
        public ArticulationBody[] articulationChain; // Root 제외한 조인트들
        private float[] targetAngles; // 각 조인트의 목표 각도 저장용 배열

        [Header("ArticulationBody 제어 설정")]
        public ControlType control = ControlType.PositionControl; // Position Control 모드
        public float stiffness = 10000f; // 목표 위치로 당기는 힘
        public float damping = 100f; // 진동 억제, 감쇠
        public float forceLimit = 100f; // 조인트에 걸 수 있는 최대 힘
        public float speed = 50f; // deg/sec 목표값에 도달하는 속도
        public float torque = 100f; // Units: Nm or N
        public float acceleration = 5f;// Units: m/s^2 / degree/s^2 속도 변화량

        [Header("UI 설정")]
        public GameObject UI;
        [HideInInspector]
        private bool isSliderControlEnabled = false; // 슬라이더 컨트롤 활성화 여부
        public TMP_InputField[] DegreeInputFields; // %로 입력받는 InputField
        private Slider[] slider;

        [Header("Set position 설정")]
        private bool manualMode = false; // Manual 모드 활성화 여부
        public List<float[]> savedManualModePos = new List<float[]>(); // Set position 저장용 리스트
        public string[] inputManualModePos; // Set position 입력   

        [Header("Target Pos 저장 및 실행")]
        public Animator IKAnimator;
        public RigBuilder IKRigBuilder;
        private RigLayer Layer_AniIK;
        private RigLayer Layer_SimulIK;
        public bool autoMode = true;

        void Start()
        {
            slider = UI.GetComponentsInChildren<Slider>();
            DegreeInputFields = UI.GetComponentsInChildren<TMP_InputField>();

            Layer_AniIK = IKRigBuilder.layers[0];
            Layer_SimulIK = IKRigBuilder.layers[1];

            // base_link 제외한 ArticulationBody 컴포넌트 가져오기
            articulationChain = this.GetComponentsInChildren<ArticulationBody>()
                .Where(joint => joint.name != "base_link").ToArray();

            // JointController 컴포넌트 추가 및 초기 설정
            int defDyanmicVal = 10;
            foreach (ArticulationBody joint in articulationChain)
            {
                joint.gameObject.AddComponent<JointController>();
                joint.jointFriction = defDyanmicVal;
                joint.angularDamping = defDyanmicVal;
                ArticulationDrive currentDrive = joint.xDrive;
                currentDrive.forceLimit = forceLimit;
                joint.xDrive = currentDrive;
            }

            // 목표 각도 배열 초기화
            targetAngles = new float[articulationChain.Length];

            // 각 조인트의 초기 목표 각도를 설정
            for (int i = 0; i < articulationChain.Length; i++)
            {
                targetAngles[i] = articulationChain[i].xDrive.target;

                // InputField 이벤트 연결
                if (DegreeInputFields.Length != 0)
                {
                    int index = i;
                    DegreeInputFields[i].onEndEdit.AddListener((input) => OnDegreeInput(index, input));
                    DegreeInputFields[i].placeholder.GetComponentInChildren<TextMeshProUGUI>().text =
                        articulationChain[i].xDrive.lowerLimit + " ~ " + articulationChain[i].xDrive.upperLimit; // 초기값 설정
                }
            }

            // Set position input string 값을 list로 변환
            if (inputManualModePos != null)
                savedManualModePos = StringTofloatList(inputManualModePos, savedManualModePos);
        }

        void Update()
        {
            if (manualMode)
            {
                bool allReached = true;

                // 모든 조인트가 목표 각도에 도달했다면
                if (WaitUntilReached(allReached))
                {
                    //manualMode = false;
                    isSliderControlEnabled = true;
                }

                if (isSliderControlEnabled)
                    SliderControl();
                else
                    SliderMonitor();
            }
        }

        #region UI 버튼 이벤트 처리
        public void StopAutoMode()
        {
            manualMode = true;
            autoMode = true; // 자동 모드 해제
            isSliderControlEnabled = true;
            Layer_AniIK.active = false; // IK 타겟 비활성화
            Layer_SimulIK.active = true; // IK 시뮬레이션 타겟 비활성화
            IKAnimator.enabled = false; // 애니메이터 비활성화
            IKRigBuilder.enabled = false; // IK 비활성화
        }

        public void StartAutoMode()
        {
            manualMode = false;
            autoMode = true;
            Layer_AniIK.active = true;
            Layer_SimulIK.active = false;
            IKRigBuilder.enabled = true;
            IKAnimator.enabled = true;

        }
        public void EmergencyStop()
        {
            if (manualMode)
            {
                manualMode = false;
                // 모든 조인트의 목표 각도를 현재 각도로 설정하여 즉시 멈춤
                for (int i = 0; i < articulationChain.Length; i++)
                {
                    // 메뉴얼 모드일 때 중지
                    targetAngles[i] = articulationChain[i].xDrive.target;
                    UpdateDirection(i);
                    //Debug.Log($"Joint {i} emergency stop at angle: {targetAngles[i]} degrees");
                }
            }
            else if (autoMode)
            {
                autoMode = false; // 자동 모드 해제
                Layer_AniIK.active = false; // IK 타겟 비활성화
                Layer_SimulIK.active = false; // IK 시뮬레이션 타겟 비활성화
            }
        }

        #endregion

        #region UI Joint Target 각도 설정 및 입력 처리
        void SliderMonitor()
        {
            foreach (var joint in articulationChain)
            {
                float angle = joint.xDrive.target; // Joint 현재 각도

                // 슬라이더 각도 정규화 (0~1 범위로 변환)
                float limitRange = Mathf.Abs(joint.xDrive.lowerLimit) + Mathf.Abs(joint.xDrive.upperLimit);
                float angleNormalized = (angle - joint.xDrive.lowerLimit) / limitRange;
                slider[joint.index - 1].value = angleNormalized;

                // 슬라이더의 텍스트 업데이트
                slider[joint.index - 1].GetComponentInChildren<TextMeshProUGUI>().text = $"{joint.name}: {angle}°";
            }
        }

        void SliderControl()
        {
            foreach (var joint in articulationChain)
            {
                // 슬라이더 값을 0~1 범위로 받아옴
                float sliderValue = slider[joint.index - 1].value;

                // 조인트의 제한 각도 가져오기
                ArticulationDrive drive = joint.xDrive;
                float lower = drive.lowerLimit;
                float upper = drive.upperLimit;

                // 슬라이더 값을 실제 각도로 변환
                float targetAngle = Mathf.Lerp(lower, upper, sliderValue);

                // target 값 설정
                targetAngles[joint.index - 1] = Mathf.RoundToInt(targetAngle);

                // 텍스트 표시 업데이트
                slider[joint.index - 1].GetComponentInChildren<TextMeshProUGUI>().text = $"{joint.name}: {targetAngle:F1}°";
            }
        }

        // InputField UI로 각 조인트의 목표 각도 설정
        public void OnDegreeInput(int jointIndex, string input)
        {
            if (float.TryParse(input, out float degree))
            {
                var joint = articulationChain[jointIndex];
                degree = Mathf.Clamp(degree, joint.xDrive.lowerLimit, joint.xDrive.upperLimit);

                float targetAngle = degree;

                targetAngles[jointIndex] = Mathf.RoundToInt(targetAngle);
                Debug.Log($"Joint {jointIndex} target angle set to: {targetAngles[jointIndex]} degrees");
            }

            UpdateDirection(jointIndex); // 조인트 방향 업데이트
            manualMode = true;
            isSliderControlEnabled = false;
        }

        // 버튼 UI 클릭 시 정해둔 Set position로 이동
        public void SetManualPos(int positionIndex)
        {
            if (positionIndex < 0 || positionIndex >= savedManualModePos.Count)
            {
                Debug.LogWarning("Invalid position index");
                return;
            }

            StopAutoMode();
            manualMode = true;
            isSliderControlEnabled = false;
            for (int i = 0; i < articulationChain.Length && i < savedManualModePos[positionIndex].Length; i++)
            {
                var drive = articulationChain[i].xDrive;
                float clampedAngle = Mathf.Clamp(savedManualModePos[positionIndex][i], drive.lowerLimit, drive.upperLimit);
                targetAngles[i] = clampedAngle;
                UpdateDirection(i); // 조인트 방향 갱신 (시각화용이라면 유지)
            }
        }

        #endregion

        #region 로봇 동작 제어, 조인트 회전 방향 업데이트

        // 목표 각도에 도달할 때까지 대기
        private bool WaitUntilReached(bool allReaced)
        {
            // 각 조인트의 목표 각도에 도달했는지 확인
            for (int j = 0; j < articulationChain.Length; j++)
            {
                float current = articulationChain[j].xDrive.target;
                float target = Mathf.RoundToInt(targetAngles[j]);
                float diff = Mathf.Abs(current - target);

                // 모든 조인트에 대해 방향 갱신 시도
                UpdateDirection(j);

                // 목표 각도에 도달하지 못한 조인트가 있다면
                if (diff > 1f) // 허용 오차
                {
                    allReaced = false;
                }
            }
            return allReaced;
        }

        // 조인트 회전 방향 업데이트
        private void UpdateDirection(int jointIndex)
        {
            if (jointIndex < 0 || jointIndex >= articulationChain.Length)
                return;

            var joint = articulationChain[jointIndex];
            JointController current = joint.GetComponent<JointController>();

            if (current.controltype != control)
                UpdateControlType(current);

            float currentTarget = joint.xDrive.target;
            float desired = targetAngles[jointIndex];

            if (Mathf.Approximately(desired, currentTarget))
                current.direction = RotationDirection.None;
            else if (desired > currentTarget)
                current.direction = RotationDirection.Positive;
            else
                current.direction = RotationDirection.Negative;
        }

        #endregion

        #region 셋팅 및 업데이트

        // input Pos 문자열 배열을 float 배열 리스트로 변환
        private List<float[]> StringTofloatList(string[] input, List<float[]> savedList)
        {
            foreach (string line in input)
            {
                string[] values = line.Split(',');
                float[] position = new float[values.Length];

                for (int j = 0; j < values.Length; j++)
                    position[j] = float.TryParse(values[j], out float val) ? val : 0f;

                savedList.Add(position);
            }
            return savedList;
        }

        // 조인트 컨트롤 타입 업데이트
        public void UpdateControlType(JointController joint)
        {
            joint.controltype = control;
            if (control == ControlType.PositionControl)
            {
                ArticulationDrive drive = joint.joint.xDrive;
                drive.stiffness = stiffness;
                drive.damping = damping;
                joint.joint.xDrive = drive;
            }
        }

        #endregion
    }
}