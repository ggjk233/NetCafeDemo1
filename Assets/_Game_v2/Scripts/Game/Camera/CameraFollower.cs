using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class CameraFollower : MonoBehaviour
{
    public float hightOffset = 10f;//相机高度偏移
    public float distanceOffset = 10f;//相机距离偏移
    public float followSpeed = 5f;//相机跟随的平滑速度

    [Header("UI 避让设置")]
    public float currentUIOffset = 0f;    // 相机偏移的数值

    public Transform target;//相机跟随的目标

    private void Start()
    {
        target = LevelManager.Instance.playerSpawnPoint;
    }

    private void LateUpdate()
    {
        if (target == null) return;
        Vector3 targetPos = target.position
            + Vector3.up * hightOffset
            - Vector3.forward * distanceOffset
            + Vector3.right * currentUIOffset;//计算相机应该在的位置
        transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * followSpeed);//平滑地移动相机到目标位置
    }
}
