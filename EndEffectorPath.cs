using System.Collections;
using System.Collections.Generic;
using Unity.Robotics.Casting.Project;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;
using UnityEngine.Animations.Rigging;

public class EndEffectorPath : MonoBehaviour
{
    [Header("로봇 제어 대상 (end-effector)")]
    public Transform endEffector;

    [Header("제어 타겟 (IK 타겟 등)")]
    public Transform moveTarget;

    [Header("이동 속도")]
    public float moveSpeed = 0.3f;
    public float rotateSpeed = 180f;

    [Header("저장된 경로")]
    public List<Transform> pathPoints = new List<Transform>();
    private RobotController robotController;
    private string path = "Assets/Json/";
    private int currentIndex = 0;
    public bool isMoving = false;

    [System.Serializable]
    public class TransformData
    {
        public float[] position;     // x, y, z
        public float[] rotation;     // x, y, z, w (Quaternion)
    }

    [System.Serializable]
    public class TransformDataList
    {
        public List<TransformData> points = new List<TransformData>();
    }

    private void Start()
    {
        robotController = this.GetComponent<RobotController>();
        path = path + this.gameObject.name + "/PathPoints.json";
    }

    public void SavePointsToJson()
    {
        TransformDataList dataList = new TransformDataList();

        foreach (Transform point in pathPoints)
        {
            TransformData data = new TransformData();
            data.position = new float[] {
            point.position.x, point.position.y, point.position.z
        };
            data.rotation = new float[] {
            point.rotation.x, point.rotation.y, point.rotation.z, point.rotation.w
        };

            dataList.points.Add(data);
        }

        string json = JsonUtility.ToJson(dataList, true);
        System.IO.File.WriteAllText(path, json);

        Debug.Log($"경로 포인트 저장 완료: {path}");
    }
    public void LoadPointsFromJson()
    {
        if (!System.IO.File.Exists(path))
        {
            Debug.LogWarning("저장된 JSON 파일이 없습니다.");
            return;
        }

        string json = System.IO.File.ReadAllText(path);
        TransformDataList dataList = JsonUtility.FromJson<TransformDataList>(json);

        ClearAllPoints(); // 기존 경로 초기화

        for (int i = 0; i < dataList.points.Count; i++)
        {
            var data = dataList.points[i];

            GameObject newPoint = new GameObject($"PathPoint_{i}");
            newPoint.transform.position = new Vector3(data.position[0], data.position[1], data.position[2]);
            newPoint.transform.rotation = new Quaternion(data.rotation[0], data.rotation[1], data.rotation[2], data.rotation[3]);

            pathPoints.Add(newPoint.transform);
        }

        Debug.Log($"경로 포인트 {pathPoints.Count}개 불러옴");
    }

    public void SaveCurrentPoint()
    {
        // 현재 타겟 위치를 저장
        GameObject newPoint = new GameObject($"PathPoint_{pathPoints.Count}");
        newPoint.transform.position = endEffector.position;
        newPoint.transform.rotation = endEffector.rotation;
        pathPoints.Add(newPoint.transform);

        Debug.Log($"위치 저장: {newPoint.transform.position}");
    }
    
    // 전체 삭제
    public void ClearAllPoints()
    {
        foreach (Transform point in pathPoints)
        {
            if (point != null)
                Destroy(point.gameObject);
        }
        pathPoints.Clear();
        Debug.Log("모든 경로 포인트 삭제됨");
    }

    public void StartPath()
    {
        if (pathPoints.Count == 0) return;

        robotController.IKRigBuilder.enabled = true;
        robotController.IKAnimator.enabled = true;
        currentIndex = 0;
        isMoving = true;
        MoveToPoint(pathPoints[currentIndex]);
    }

    private void MoveToPoint(Transform targetPoint)
    {
        // IK 타겟이나 로봇 제어 대상에 목표 설정
        if (moveTarget != null)
        {
            moveTarget.position = targetPoint.position;
            moveTarget.rotation = targetPoint.rotation;
        }

        Debug.Log($"이동 시작: {targetPoint.position}");
    }

    private void Update()
    {
        if (!isMoving || currentIndex >= pathPoints.Count)
            return;

        Transform target = pathPoints[currentIndex];

        // 위치 이동: 일정 속도로 타겟 위치로 이동
        moveTarget.position = Vector3.MoveTowards(
            moveTarget.position,
            target.position,
            moveSpeed * Time.deltaTime);

        // 회전 이동: 일정 속도로 타겟 회전으로 이동
        moveTarget.rotation = Quaternion.RotateTowards(
            moveTarget.rotation,
            target.rotation,
            rotateSpeed * Time.deltaTime);

        // 도달 판정
        float posDist = Vector3.Distance(moveTarget.position, target.position);
        float rotDist = Quaternion.Angle(moveTarget.rotation, target.rotation);

        if (posDist < 0.005f && rotDist < 1f)
        {
            currentIndex++;
            if (currentIndex >= pathPoints.Count)
            {
                //robotController.StopAutoMode();
                //isMoving = false;
                currentIndex = 0; 
            }
        }
    }
}
