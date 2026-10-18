using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BoxGetKicked : MonoBehaviour, IKickable
{
    private Rigidbody rb;
    [SerializeField] private float offsetRange = 0.5f; // 偏心偏移范围

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }
    public void GetKicked(KickData kickData, GameObject master)
    {
        Vector3 applyDir = kickData.kickDir.normalized;

        // 1. 在箱子中心附近随机生成一个偏移击打点
        Vector3 randomOffset = Random.insideUnitSphere * offsetRange;
        Vector3 hitPoint = transform.position + randomOffset;

        // 2. 在这个偏心点施加力（物理引擎会自动算出旋转）
        rb.AddForceAtPosition(applyDir * kickData.force, hitPoint, ForceMode.Impulse);
    }
}
