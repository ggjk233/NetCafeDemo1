using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PCGetKicked : MonoBehaviour, IKickable
{
    private PCStation pc;

    [Header("音效设置")]
    public AudioClip brokenSound;
    public AudioSource audioSource;

    private void Awake()
    {
        pc = GetComponent<PCStation>();
        audioSource = GetComponent<AudioSource>();
    }

    // 接收玩家 K 键的物理踢击
    public void GetKicked(KickData kickData, GameObject master)
    {
        if (pc == null) return;

        // 状态翻转：好的变坏
        if (!pc.isBroken)
        {
            BreakPC();
        }
        //else
        //{
        //    FixPC();
        //}

        pc.OnPCBroken(pc.isBroken);
    }

    /// <summary>
    /// 电脑坏掉的逻辑（可由玩家恶意踢坏，也可由顾客触发需求自然弄坏）
    /// </summary>
    public void BreakPC()
    {
        pc.isBroken = true;

        if (brokenSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(brokenSound);
        }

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
}
