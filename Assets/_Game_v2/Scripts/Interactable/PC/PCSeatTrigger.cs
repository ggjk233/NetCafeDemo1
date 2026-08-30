using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PCSeatTrigger : MonoBehaviour
{
    [Header("手动拖入电脑主体")]
    public PCStation station;

    private void OnCollisionEnter(Collision collision)
    {
        // 1. 如果电脑都没分配人，直接忽略
        if (station.currentCustomer == null) return;

        // 2. 判断进来的碰撞体，是不是属于分配给这台机子的那个顾客，且不在眩晕状态
        if (collision.gameObject == station.currentCustomer.gameObject && station.currentCustomer.currentState != AIBrain.CustomerState.Stunned)
        {
            SnapCustomerToSeat(station.currentCustomer);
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
