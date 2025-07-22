using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unity.Robotics.Arti.Control
{
    public class JointControl : MonoBehaviour
    {
        Unity.Robotics.Arti.Control.ArtiControl controller;

        public Unity.Robotics.Arti.Control.RotationDirection direction;
        public Unity.Robotics.Arti.Control.ControlType controltype;
        public float speed;
        public float torque;
        public float acceleration;
        public ArticulationBody joint;


        void Start()
        {
            direction = 0;
            controller = (Unity.Robotics.Arti.Control.ArtiControl)this.GetComponentInParent(typeof(Unity.Robotics.Arti.Control.ArtiControl));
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
                if (controltype == Unity.Robotics.Arti.Control.ControlType.PositionControl)
                {
                    ArticulationDrive currentDrive = joint.xDrive;
                    float newTargetDelta = (int)direction * Time.fixedDeltaTime * speed;

                    if (joint.jointType == ArticulationJointType.RevoluteJoint)
                    {
                        if (joint.twistLock == ArticulationDofLock.LimitedMotion)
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

                    joint.xDrive = currentDrive;

                }
            }
        }
    }
}