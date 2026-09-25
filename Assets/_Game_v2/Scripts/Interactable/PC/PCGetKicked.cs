using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PCGetKicked : MonoBehaviour, IKickable
{
    private PCStation pc;

    private void Awake()
    {
        pc = GetComponent<PCStation>();
    }

    // 接收玩家 K 键的物理踢击
    public void GetKicked(Vector3 kickDir, float force)
    {
        if (pc == null) return;

        // 状态翻转：好的变坏，坏的变好
        if (!pc.isBroken)
        {
            BreakPC();
        }
        else
        {
            FixPC();
        }

        pc.OnPCBroken(pc.isBroken);
    }

    /// <summary>
    /// 电脑坏掉的逻辑（可由玩家恶意踢坏，也可由顾客触发需求自然弄坏）
    /// </summary>
    public void BreakPC()
    {
        pc.isBroken = true;

        // 播放冒烟/碎屏特效
        if (pc.brokenEffect != null) pc.brokenEffect.PlayEffect();

        //// 连带影响：通知正在使用这台机子的人
        //if (pc.currentCustomer != null)
        //{
        //    // 如果顾客正在好好打游戏，结果电脑被玩家一脚干碎了 (玩家恶意行为)
        //    if (pc.currentCustomer.currentState == AIBrain.CustomerState.Playing)
        //    {
        //        // 顾客被迫停止游戏，陷入发呆等待（你的 AIBrain 需要有这个枚举状态）
        //        pc.currentCustomer.ChangeState(AIBrain.CustomerState.WaitingForRepair);
        //        Debug.Log("玩家恶意破坏电脑，顾客被迫停机！");
        //    }
        //}
    }

    /// <summary>
    /// 电脑修好的逻辑（玩家踢一脚坏电脑）
    /// </summary>
    public void FixPC()
    {
        pc.isBroken = false;

        // 关闭冒烟特效
        if (pc.brokenEffect != null) pc.brokenEffect.StopEffect();

        // 连带影响：解决历史遗留问题
        if (pc.currentCustomer != null)
        {
            AIHasNeeds needs = pc.currentCustomer.GetComponent<AIHasNeeds>();

            //// 情况 1：这台电脑是之前被玩家恶意踢坏的。现在玩家良心发现给修好了。
            //if (pc.currentCustomer.currentState == AIBrain.CustomerState.WaitingForRepair)
            //{
            //    pc.currentCustomer.ChangeState(AIBrain.CustomerState.Playing);
            //    Debug.Log("电脑修好了，无辜顾客继续打游戏！");
            //}
            // 情况 2：这是顾客的自然需求。顾客正眼巴巴等着你来修呢。
            if (pc.currentCustomer.currentState == AIBrain.CustomerState.HasNeed &&
                     needs != null && needs.currentNeed == AIHasNeeds.AllNeeds.RepairPC)
            {
                // 调用统一的完成接口，清理需求状态并自动切回 Playing
                needs.FinishNeed();
            }
        }
    }
}
