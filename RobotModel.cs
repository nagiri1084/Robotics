using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[System.Serializable]
public class JointState
{
    [SerializeField] private string jointName;
    [SerializeField] private float currentAngle;
    [SerializeField] private float lowerLimit;
    [SerializeField] private float upperLimit;

    public string JointName => jointName;
    public float CurrentAngle => currentAngle;
    public float LowerLimit => lowerLimit;
    public float UpperLimit => upperLimit;

    public JointState(string name, ArticulationDrive drive)
    {
        jointName = name;
        currentAngle = drive.target;
        lowerLimit = drive.lowerLimit;
        upperLimit = drive.upperLimit;
    }

    public float ClampAngle(float angle) => Mathf.Clamp(angle, lowerLimit, upperLimit);

    public void SetAngle(float angle)
    {
        currentAngle = ClampAngle(angle);
    }
}

public class RobotJoint
{
    public ArticulationBody Body { get; }
    public JointState State { get; }
    public string Name => State.JointName;

    public RobotJoint(ArticulationBody body)
    {
        Body = body;
        State = new JointState(body.name, body.xDrive);
    }

    public void ApplyAngle(float angle)
    {
        var drive = Body.xDrive;
        var clamped = State.ClampAngle(angle);
        drive.target = clamped;
        Body.xDrive = drive;
        State.SetAngle(clamped);
    }

    public void SyncFromPhysics()
    {
        var angleDeg = Body.jointPosition[0] * Mathf.Rad2Deg;
        ApplyAngle(angleDeg);
    }
}

public class RobotModel : MonoBehaviour
{
    [Header("로봇 조인트 목록")]
    [SerializeField] private ArticulationBody[] articulationChain;

    private readonly Dictionary<string, RobotJoint> jointsByName = new Dictionary<string, RobotJoint>();
    private readonly List<RobotJoint> jointsInOrder = new List<RobotJoint>();

    public IReadOnlyList<ArticulationBody> ArticulationChain => articulationChain;
    public IReadOnlyList<RobotJoint> Joints => jointsInOrder;
    public IReadOnlyDictionary<string, RobotJoint> JointsByName => jointsByName;

    void Awake()
    {
        BuildJointCache();
    }

    public void BuildJointCache()
    {
        jointsByName.Clear();
        jointsInOrder.Clear();

        var bodies = articulationChain != null && articulationChain.Length > 0
            ? articulationChain
            : GetComponentsInChildren<ArticulationBody>();

        foreach (var body in bodies)
        {
            if (body.name == "base_link" || jointsByName.ContainsKey(body.name)) continue;
            var joint = new RobotJoint(body);
            jointsByName[body.name] = joint;
            jointsInOrder.Add(joint);
        }
    }

    public bool TryGetJoint(string name, out RobotJoint joint) => jointsByName.TryGetValue(name, out joint);

    public bool TryUpdateJointAngle(string jointName, float newAngle)
    {
        if (!TryGetJoint(jointName, out var joint)) return false;
        joint.ApplyAngle(newAngle);
        return true;
    }

    public bool TryUpdateJointAngle(int index, float newAngle)
    {
        if (index < 0 || index >= jointsInOrder.Count) return false;
        jointsInOrder[index].ApplyAngle(newAngle);
        return true;
    }

    public void SyncAllFromPhysics()
    {
        foreach (var joint in jointsInOrder)
        {
            joint.SyncFromPhysics();
        }
    }

    public IReadOnlyList<JointState> GetAllJointStates() => jointsInOrder.Select(j => j.State).ToList();

    public float[] GetAllJointAngles()
    {
        var angles = new float[jointsInOrder.Count];
        for (int i = 0; i < jointsInOrder.Count; i++)
        {
            angles[i] = jointsInOrder[i].State.CurrentAngle;
        }
        return angles;
    }
}
