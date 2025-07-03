using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Unity.Robotics.Casting.Project;

public class MonitoringUIManaged : MonoBehaviour
{
    // Angle State UI Sliders
    public Slider[] slider;
    public TMP_InputField[] xyzInputFields;
    public TMP_InputField[] quaternionInputFields;
    public GameObject Gripper;

    [Header("로봇 컨트롤러 설정")]
    public RobotController controller;

    private void Start()
    {
        slider = GetComponentsInChildren<Slider>();
    }

    private void Update()
    {
        //if(controller.isSliderControlEnabled)
        //    SliderControl();
        //else
        //    SliderMonitor();
        //GetGripperPosition();
        //GetGripperQuaternion();
    }

    void SliderMonitor()
    {
        if (controller == null || controller.articulationChain == null)
        {
            return;
        }
        foreach (var joint in controller.articulationChain)
        {
            // slider가 null이거나 joint의 index가 slider 배열의 범위를 벗어나는 경우를 확인
            if (slider == null || joint.index < 1 || joint.index > slider.Length)
            {
                continue; 
            }

            float angle = joint.xDrive.target; // Joint 현재 각도

            // 슬라이더 각도 정규화 (0~1 범위로 변환)
            float limitRange = Mathf.Abs(joint.xDrive.lowerLimit) + Mathf.Abs(joint.xDrive.upperLimit);
            float angleNormalized = (angle - joint.xDrive.lowerLimit) / limitRange;
            slider[joint.index-1].value = angleNormalized;

            // 슬라이더의 텍스트 업데이트
            slider[joint.index-1].GetComponentInChildren<TextMeshProUGUI>().text = $"{joint.name}: {angle}°";
        }
    }

    void SliderControl()
    {
        if (controller == null || controller.articulationChain == null)
        {
            return;
        }
        foreach (var joint in controller.articulationChain)
        {
            // slider가 null이거나 joint index가 slider 배열의 범위를 벗어나는 경우
            if (slider == null || joint.index < 1 || joint.index > slider.Length)
            {
                continue;
            }

            // 슬라이더 값을 0~1 범위로 받아옴
            float sliderValue = slider[joint.index - 1].value;

            // 조인트의 제한 각도 가져오기
            ArticulationDrive drive = joint.xDrive;
            float lower = drive.lowerLimit;
            float upper = drive.upperLimit;

            // 슬라이더 값을 실제 각도로 변환
            float targetAngle = Mathf.Lerp(lower, upper, sliderValue);

            // target 값 설정
            drive.target = targetAngle;
            joint.xDrive = drive;

            // 텍스트 표시 업데이트
            slider[joint.index - 1].GetComponentInChildren<TextMeshProUGUI>().text = $"{joint.name}: {targetAngle:F1}°";
        }
    }

    //로봇의 Gripper 위치 xyz 값 가져오는 기능
    void GetGripperPosition()
    {
        if (Gripper == null)
        {
            return;
        }
        Vector3 gripperPosition = Gripper.transform.position;
        xyzInputFields[0].text = gripperPosition.x.ToString("F2");
        xyzInputFields[1].text = gripperPosition.y.ToString("F2");
        xyzInputFields[2].text = gripperPosition.z.ToString("F2");
    }

    //로봇의 바라보는 방향 가져오는 기능
    void GetGripperQuaternion()
    {
        if (Gripper == null)
        {
            return;
        }
        Quaternion gripperRotation = Gripper.transform.rotation;
        quaternionInputFields[0].text = gripperRotation.x.ToString("F2");
        quaternionInputFields[1].text = gripperRotation.y.ToString("F2");
        quaternionInputFields[2].text = gripperRotation.z.ToString("F2");
        quaternionInputFields[3].text = gripperRotation.w.ToString("F2");
    }

    //joint 입력 값??
}