using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Robotics.Casting.Project;

public class JointController : MonoBehaviour
{
    Unity.Robotics.Casting.Project.RobotController controller;

    public Unity.Robotics.Casting.Project.RotationDirection direction;
    public Unity.Robotics.Casting.Project.ControlType controltype;
    public float speed;
    public float torque;
    public float acceleration;
    public ArticulationBody joint;


    void Start()
    {
        direction = 0;
        controller = (Unity.Robotics.Casting.Project.RobotController)this.GetComponentInParent(typeof(Unity.Robotics.Casting.Project.RobotController));
        joint = this.GetComponent<ArticulationBody>();
        controller.UpdateControlType(this);
        speed = controller.speed;
        torque = controller.torque;
        acceleration = controller.acceleration;
    }

    void FixedUpdate()
    {

        speed = controller.speed;
        torque = controller.torque;
        acceleration = controller.acceleration;


        if (joint.jointType != ArticulationJointType.FixedJoint)
        {
            if (controltype == Unity.Robotics.Casting.Project.ControlType.PositionControl)
            {
                ArticulationDrive currentDrive = joint.xDrive;
                float newTargetDelta = (int)direction * Time.fixedDeltaTime * speed;

                // 조인트 타입에 따라 타겟 업데이트 로직 처리

                // RevoluteJoint에 대한 처리
                if (joint.jointType == ArticulationJointType.RevoluteJoint)
                {
                    // 회전에 대한 제한이 있는 경우
                    if (joint.twistLock == ArticulationDofLock.LimitedMotion)
                    {
                        // 제한된 회전 범위 내에서 타겟 업데이트
                        if (newTargetDelta + currentDrive.target > currentDrive.upperLimit)
                        {
                            currentDrive.target = currentDrive.upperLimit;
                        }
                        else if (newTargetDelta + currentDrive.target < currentDrive.lowerLimit)
                        {
                            currentDrive.target = currentDrive.lowerLimit;
                        }
                        else
                        {
                            currentDrive.target += newTargetDelta;
                        }
                    }
                    else
                    {
                        currentDrive.target += newTargetDelta;

                    }
                }
                // PrismaticJoint에 대한 처리
                else if (joint.jointType == ArticulationJointType.PrismaticJoint)
                {
                    if (joint.linearLockX == ArticulationDofLock.LimitedMotion)
                    {
                        if (newTargetDelta + currentDrive.target > currentDrive.upperLimit)
                        {
                            currentDrive.target = currentDrive.upperLimit;
                        }
                        else if (newTargetDelta + currentDrive.target < currentDrive.lowerLimit)
                        {
                            currentDrive.target = currentDrive.lowerLimit;
                        }
                        else
                        {
                            currentDrive.target += newTargetDelta;
                        }
                    }
                    else
                    {
                        currentDrive.target += newTargetDelta;

                    }
                }

                // 타겟 업데이트 후 드라이브 설정
                joint.xDrive = currentDrive;

            }
        }
    }
}
