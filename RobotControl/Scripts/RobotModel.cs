using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Robotics.Arti.Control;
using UnityEngine;

namespace Unity.Robotics.Robot.Control
{
    [DefaultExecutionOrder(-99)]
    public class RobotModel : MonoBehaviour
    {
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
        void Awake()
        {
            // ArticulationBody Setup
            articulationChain = this.GetComponentsInChildren<ArticulationBody>().Skip(1).ToArray();
            int defDyanmicVal = 10;
            targetAngle = new float[articulationChain.Length];

            for (int i = 0; i < articulationChain.Length; i++)
            {
                ArticulationBody joint = articulationChain[i];
                joint.jointFriction = defDyanmicVal;
                joint.angularDamping = defDyanmicVal;
                ArticulationDrive drive = joint.xDrive;
                drive.stiffness = stiffness;
                drive.damping = damping;
                drive.forceLimit = forceLimit;
                joint.xDrive = drive;
                targetAngle[i] = articulationChain[i].xDrive.target;

            }
        }

        public float[] UpdateJointAngle()
        {
            //targetAngle -> joint,xDrive.target -> JointState.currentAngle 순으로 변경

            for (int i = 0; i < targetAngle.Length; i++)
            {
                var joint = articulationChain[i];

                var drive = joint.xDrive;
                targetAngle[i] = Mathf.Clamp(targetAngle[i], drive.lowerLimit, drive.upperLimit);
                float current = drive.target;
                float target = Mathf.RoundToInt(targetAngle[i]);
                float diff = Mathf.Abs(current - target);

                if (diff > 1f)
                {
                    drive.target = target;
                    joint.xDrive = drive;
                }
            }
            return targetAngle;
        }
    }
}