using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class PCStation : MonoBehaviour
{
    [Header("电脑状态")]
    public bool isOccupied = false;//电脑是否被占用
    public AIBrain currentCustomer = null;//当前电脑的顾客
    public bool isBroken = false;//电脑是否坏掉

    [Header("座位配置")]
    [Tooltip("椅子模型的位置")]
    public Transform seatPoint;
    [Tooltip("动画微调：因为模型屁股不一定完美对齐，用这个在坐下瞬间微调坐标")]
    public Vector3 sitOffset = new Vector3(0, 0.2f, 0);

    [Header("视觉特效")]
    public GameObject visualEffect; // 交互后的视觉特效
    public SmokeParticleController brokenEffect; // 电脑坏掉的视觉特效

    public Action<AIBrain> OnSeatUpdate;
    public Action<bool> OnBrokenUpdate;

    public void OccupySeat(AIBrain customer)
    {
        isOccupied = true;
        currentCustomer = customer;
        OnSeatUpdate?.Invoke(customer);
    }

    public void VacateSeat()
    {
        isOccupied = false;
        currentCustomer = null;
        OnSeatUpdate?.Invoke(null);
    }

    public void OnPCBroken(bool isBroken)
    {
        this.isBroken = isBroken;
        OnBrokenUpdate?.Invoke(isBroken);
    }

    /// <summary>
    /// 电脑修好的逻辑
    /// </summary>
    public void FixPC(int amount)
    {
        isBroken = false;

        // 关闭冒烟特效
        if (brokenEffect != null) brokenEffect.StopEffect();

        // 连带影响：解决历史遗留问题
        if (currentCustomer != null)
        {
            AIHasNeeds needs = currentCustomer.GetComponent<AIHasNeeds>();

            //// 情况 1：这台电脑是之前被玩家恶意踢坏的。现在玩家良心发现给修好了。
            //if (currentCustomer.currentState == AIBrain.CustomerState.WaitingForRepair)
            //{
            //    currentCustomer.ChangeState(AIBrain.CustomerState.Playing);
            //    Debug.Log("电脑修好了，无辜顾客继续打游戏！");
            //}
            // 情况 2：这是顾客的自然需求。顾客正眼巴巴等着你来修呢。
            if (currentCustomer.currentState == AIBrain.CustomerState.HasNeed &&
                     needs != null && needs.currentNeed == AIHasNeeds.AllNeeds.RepairPC)
            {
                // 调用统一的完成接口，清理需求状态并自动切回 Playing
                needs.FinishNeed(amount);
            }
        }

        OnBrokenUpdate?.Invoke(isBroken);
    }
}
