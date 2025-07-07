using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;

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