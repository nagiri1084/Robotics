using UnityEngine;

public class JointGizmoVisualizer : MonoBehaviour
{
    public Transform[] joints;

    private void OnDrawGizmos()
    {
        if (joints == null || joints.Length < 2)
            return;

        for (int i = 1; i < joints.Length - 1; i++)
        {
            Transform a = joints[i];
            Transform b = joints[i + 1];

            if (a == null || b == null)
                continue;

            Vector3 diff = b.position - a.position;

            // 1️ 연결 벡터 (조인트 간 거리)
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(a.position, b.position);

            // 2️ 기준 조인트의 로컬 축 (forward = blue, up = green, right = red)
            float axisLength = 0.1f;
            Gizmos.color = Color.red;
            Gizmos.DrawLine(a.position, a.position + a.right * axisLength);
            Gizmos.color = Color.green;
            Gizmos.DrawLine(a.position, a.position + a.up * axisLength);
            Gizmos.color = Color.blue;
            Gizmos.DrawLine(a.position, a.position + a.forward * axisLength);

            // 3 forward 방향으로 투영된 벡터
            Vector3 projected1 = Vector3.Project(diff, a.forward);
            Vector3 projected2 = Vector3.Project(diff, a.up);
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(a.position, a.position + projected1);
            Gizmos.DrawLine(a.position, a.position + projected2);

            // 4️ 길이 디버깅 출력
#if UNITY_EDITOR
            UnityEditor.Handles.Label(
                a.position + Vector3.up * 0.15f,
                $"l[{i}] = {diff.magnitude:F3}\nProj(fwd) = {projected1.magnitude:F3}",
                $"l[{i}] = {diff.magnitude:F3}\nProj(fwd) = {projected2.magnitude:F3}"
            );
#endif
        }
    }
}
