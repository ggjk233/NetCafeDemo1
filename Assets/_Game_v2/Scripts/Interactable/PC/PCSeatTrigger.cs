using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PCSeatTrigger : MonoBehaviour
{
    [Header("手动拖入电脑主体")]
    public PCStation station;

    private void OnCollisionEnter(Collision collision)
    {
        // 1. 判断进来的碰撞体，是不是顾客类型
        AIBrain customer = collision.gameObject.GetComponent<AIBrain>();

        if (customer == null) return;

        // 2. 只有当顾客的当前电脑是这台电脑，并且顾客正在玩游戏状态，且电脑没有被占用时，才允许入座
        if (customer.currentPC == station && !station.isOccupied)
        {
            if (customer.currentState == AIBrain.CustomerState.Playing ||
               customer.currentState == AIBrain.CustomerState.HasNeed)
            {
                SnapCustomerToSeat(customer);

                // 3. 电脑锁住机子，登记身份
                station.OccupySeat(customer);
            }   
        }
    }

    private void SnapCustomerToSeat(AIBrain customer)
    {
        // 1. 瞬间剥夺物理和寻路控制权，防止和椅子的碰撞体重叠导致乱抖
        if (customer.mover != null && customer.mover.agent != null)
        {
            customer.mover.agent.enabled = false;
        }

        Rigidbody rb = customer.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true; // 开启运动学，无视物理推挤
        }

        // 2. 瞬移并加上微调参数
        customer.transform.position = transform.position + station.sitOffset;

        // 3. 修正朝向（让他看着电脑屏幕）
        customer.transform.rotation = Quaternion.LookRotation(-transform.right);

        // 4. 播放动画
        Animator anim = customer.GetComponent<Animator>();
        if (anim != null)
        {
            anim.SetBool("ai_play", true);
        }
        if (station.visualEffect != null)
        {
            station.visualEffect.SetActive(true);
        }

        Debug.Log("顾客完美入座！");
    }
}
