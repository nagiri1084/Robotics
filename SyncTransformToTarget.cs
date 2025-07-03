using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SyncTransformToTarget : MonoBehaviour
{
    public Transform syncTargetJoint; // 따라갈 목표 지점
    public bool position = false;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void LateUpdate()
    {
        this.transform.rotation = syncTargetJoint.rotation;
        if (position)
        {
            this.transform.position = syncTargetJoint.position;
        }
    }
}
