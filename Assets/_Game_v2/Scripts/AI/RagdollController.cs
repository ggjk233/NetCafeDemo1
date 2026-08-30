using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class RagdollController : MonoBehaviour
{
    private Animator parentAnimator;
    private Collider parentCollider;
    private NavMeshAgent parentAgent;
    private Rigidbody parentRigidbody;

    private Rigidbody[] ragdollRigidbodies;
    private Collider[] ragdollColliders;

    private void Awake()
    {
        //初始化获取所有子物体的刚体和碰撞器
        ragdollRigidbodies = GetComponentsInChildren<Rigidbody>();
        ragdollColliders = GetComponentsInChildren<Collider>();

        parentAgent = GetComponentInParent<NavMeshAgent>();
        parentAnimator = GetComponentInParent<Animator>();
        parentCollider = GetComponentInParent<Collider>();
        parentRigidbody = GetComponentInParent<Rigidbody>();

        ToggleRagdoll(false);//初始状态为非布娃娃状态
    }

    public void ToggleRagdoll(bool isRagdoll)//切换布娃娃状态
    {
        if (parentAnimator) parentAnimator.enabled = !isRagdoll;//如果是布娃娃状态，禁用动画器，否则启用动画器
        if (parentRigidbody) parentRigidbody.isKinematic = isRagdoll;
        foreach (var rb in ragdollRigidbodies)
        {
            rb.isKinematic = !isRagdoll;
        }
        foreach (var col in ragdollColliders)
        {
            col.enabled = isRagdoll;
        }
        if (parentCollider) parentCollider.enabled = !isRagdoll; //禁用父物体的碰撞器，避免与布娃娃碰撞
        if (parentAgent) parentAgent.enabled = !isRagdoll; //禁用父物体的NavMeshAgent，避免与布娃娃碰撞
    }

    // 专门用来接收物理推力的接口
    public void ApplyImpact(Vector3 forceVector)
    {
        if (ragdollRigidbodies.Length == 0) return;

        // 寻找主骨盆 (Hips) 作为主要受力点
        Rigidbody rootRb = null;
        if (parentAnimator != null && parentAnimator.isHuman)
        {
            Transform hips = parentAnimator.GetBoneTransform(HumanBodyBones.Hips);
            if (hips != null) rootRb = hips.GetComponent<Rigidbody>();
        }

        // 如果不是标准人形骨骼，退而求其次取第一个刚体（通常也是根节点）
        if (rootRb == null) rootRb = ragdollRigidbodies[0];

        // 将爆发力直接打在布娃娃的真实肉体上！
        rootRb.AddForce(forceVector, ForceMode.Impulse);
    }

    // 获取布娃娃当前的真实世界位置（用于起身后把父物体拉过来）
    public Vector3 GetHipsPosition()
    {
        if (parentAnimator != null && parentAnimator.isHuman)
        {
            Transform hips = parentAnimator.GetBoneTransform(HumanBodyBones.Hips);
            if (hips != null) return hips.position;
        }
        return ragdollRigidbodies.Length > 0 ? ragdollRigidbodies[0].position : transform.position;
    }

    // 获取布娃娃的核心刚体（通常是骨盆）
    public Rigidbody GetHipsRigidbody()
    {
        if (ragdollRigidbodies != null && ragdollRigidbodies.Length > 0)
        {
            return ragdollRigidbodies[0];
        }
        return null;
    }

    ////测试：按P键模拟死亡并开启布娃娃
    //private void Update()
    //{
    //    if (Input.GetKeyDown(KeyCode.P))
    //    {
    //        ToggleRagdoll(true);
    //    }
    //}
}
