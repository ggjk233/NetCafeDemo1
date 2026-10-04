using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;

public class AIMover : MonoBehaviour
{
    [Header("移动相关")]
    public float moveSpeed = 2f;
    public float speedOffset = 0.5f; // 用于微调速度的偏移量
    public float rotateSpeed = 1000f;

    public Transform target;

    [Header("当前移速")]
    public float currentSpeed;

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
            Vector3 moveDirection = agent.velocity;
            moveDirection.y = 0f;
            //自定义旋转逻辑，让角色朝向移动方向
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection.normalized);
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
        // 瞬间把Agent吸附到离它最近的有效导航网格上
        agent.Warp(transform.position);

        currentSpeed = UnityEngine.Random.Range(moveSpeed - speedOffset, moveSpeed + speedOffset);
        agent.speed = currentSpeed;
    }
    public void SetTarget(Transform target)//设置寻路目标，供外部调用
    {
        this.target = target;
    }
}
