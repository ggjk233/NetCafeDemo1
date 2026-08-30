using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TrashcanGetKicked : MonoBehaviour, IKickable
{
    [Header("垃圾桶状态")]
    public bool isKicked = false;

    [Header("垃圾桶部件")]
    public GameObject TrashcanLid;

    [SerializeField] private float offsetRange = 0.5f; // 偏心偏移范围
    
    private Rigidbody rb;
    private Animator animator;

    private void Awake()
    {
        rb = TrashcanLid.GetComponent<Rigidbody>();// 桶盖的组件
        animator = GetComponent<Animator>();// 主物体的组件
    }

    public void GetKicked(Vector3 kickDir, float force)
    {
        if (isKicked) return;

        // 在箱子中心附近随机生成一个偏移击打点
        Vector3 randomOffset = Random.insideUnitSphere * offsetRange;
        Vector3 hitPoint = transform.position + randomOffset;

        // 在这个偏心点施加力（物理引擎会自动算出旋转）
        rb.constraints = RigidbodyConstraints.None;// 关闭锁定

        if (animator != null) animator.enabled = false;// 关闭动画控制
        rb.AddForceAtPosition(Vector3.up * force, hitPoint, ForceMode.Impulse);

        isKicked = true;

        DG_VFX.DoFadeAndDisable(TrashcanLid, 2f, 2f, false);
    }
}
