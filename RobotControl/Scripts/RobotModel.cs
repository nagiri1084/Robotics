using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Robotics.Arti.Control;
using UnityEngine;

[System.Serializable]
public class JointState
{
    public string jointName;
    public float currentAngle;
    public float lowerLimit;
    public float upperLimit;

    public JointState(string name, float current, float lower, float upper)
    {
        jointName = name;
        currentAngle = current;
        lowerLimit = lower;
        upperLimit = upper;
    }

    public void SetAngle(float angle)
    {
        currentAngle = Mathf.Clamp(angle, lowerLimit, upperLimit);
    }
}

public class RobotModel : MonoBehaviour
{
    [Header("Arti Angle Control")]
    public ArticulationBody[] articulationChain;
    public List<JointState> jointStates = new List<JointState>();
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
            ArticulationDrive currentDrive = joint.xDrive;
            currentDrive.forceLimit = forceLimit;
            joint.xDrive = currentDrive;
            targetAngle[i] = articulationChain[i].xDrive.target;

            jointStates.Add(new JointState(
                joint.name,
                currentDrive.target,
                currentDrive.lowerLimit,
                currentDrive.upperLimit
            ));
        }
    }

    public void UpdateAngle()
    {
        for (int i = 0; i < targetAngle.Length; i++)
        {
            float current = articulationChain[i].xDrive.target;
            float target = Mathf.RoundToInt(targetAngle[i]);
            float diff = Mathf.Abs(current - target);

            if (diff > 1f)
            {
                // Update the target angle for the articulation body
                jointStates[i].SetAngle(target);
                ArticulationBody joint = articulationChain[i];
                ArticulationDrive drive = joint.xDrive;
                drive.target = target;
                joint.xDrive = drive;
            }
        }
    }
}
