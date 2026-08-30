using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class AIMover : MonoBehaviour
{
    [Header("移动相关")]
    public float moveSpeed = 3.5f;
    public float rotateSpeed = 120f;

    public Transform target;

    public NavMeshAgent agent { get; private set; }
    private Animator animator;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.updateRotation = false;//关闭自动旋转，使用自定义旋转逻辑

        animator = GetComponent<Animator>();
    }
    private void Start()
    {
        InitMove();
    }
    private void Update()
    {
        if (agent != null && target != null && agent.enabled)
        {
            agent.SetDestination(target.position);
        }
        if(agent.velocity.sqrMagnitude > 0.1f)//如果有移动
        {
            //自定义旋转逻辑，让角色朝向移动方向
            Quaternion targetRotation = Quaternion.LookRotation(agent.velocity.normalized);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotateSpeed * Time.deltaTime);
        }

        //动画控制相关逻辑
        if(agent.velocity.sqrMagnitude > 0.1f)
        {
            animator.SetBool("isWalking", true);
        }
        else
        {
            animator.SetBool("isWalking", false);
        }
    }

    private void InitMove()//初始化移动参数
    {
        agent.speed = moveSpeed;
    }
    public void SetTarget(Transform target)//设置寻路目标，供外部调用
    {
        this.target = target;
    }
}
