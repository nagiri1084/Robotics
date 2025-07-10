using UnityEngine;

public class CollisionIndicator : MonoBehaviour
{
    public GameObject hitEffectPrefab;
    private RobotController robotController;

    //void OnTriggerEnter(Collider collision)
    //{
    //    Debug.Log($"충돌 발생: {collision.gameObject.name} at ");
    //    //ContactPoint contact = collision.contacts[0];
    //    //Vector3 hitPoint = contact.point;
    //    //Vector3 normal = contact.normal;
    //
    //    // 충돌 위치에 표시 생성
    //    if (hitEffectPrefab != null)
    //    {
    //        //collision.gameObject.GetComponent<RobotController>().EmergencyStop(); // 로봇 긴급 정지
    //        this.transform.GetComponentInParent<RobotController>().EmergencyStop(); // 로봇 긴급 정지
    //        //GameObject indicator = Instantiate(hitEffectPrefab, hitPoint, Quaternion.LookRotation(normal));
    //        //Destroy(indicator, 1.5f); // 1.5초 후 파괴;
    //    }
    //}

    void OnCollisionEnter(Collision collision)
    {
        Debug.Log($"충돌 발생: {collision.gameObject.name} at ");
        ContactPoint contact = collision.contacts[0];
        Vector3 hitPoint = contact.point;
        Vector3 normal = contact.normal;

        // 충돌 위치에 표시 생성
        robotController = collision.gameObject.transform.GetComponentInParent<RobotController>(); // 로봇 긴급 정지
        if(robotController != null)
        {
            robotController.EmergencyStop(); // 로봇 긴급 정지
        }
        else
            this.transform.GetComponentInParent<RobotController>().EmergencyStop();
        GameObject indicator = Instantiate(hitEffectPrefab, hitPoint, Quaternion.LookRotation(normal));
        Destroy(indicator, 1.5f); // 1.5초 후 파괴;
    }

}
