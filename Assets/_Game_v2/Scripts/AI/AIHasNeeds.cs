using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AIHasNeeds : MonoBehaviour
{
    public enum AllNeeds
    {
        None,
        RepairPC,// 修电脑
        UseWC,// 上厕所
        Order,// 点餐
    }

    private static readonly AllNeeds[] ValidNeeds = { AllNeeds.RepairPC };

    [Header("上机需求设置")]
    public float minPlayTime = 15f;
    public float maxPlayTime = 30f;

    [Header("点餐需求设置")]
    public MenuDatabase menu;// 可以点的菜单

    [Header("需求相关设置")]
    public int maxNeedsCount = 3; // 最多可以触发几次需求
    [Tooltip("一轮游戏结束后，触发新需求的概率 (0-100)")]
    [Range(0, 100)]
    public float needProbability = 75f;

    [Header("当前状态监控")]
    public AllNeeds currentNeed = AllNeeds.None; // 当前触发的需求

    [HideInInspector] public int currentNeedsCount = 0; // 当前已经触发了多少次需求
    [HideInInspector] public float currentPlayTimer = 0f;
    [HideInInspector] public float targetPlayTime = 0f;
    [HideInInspector] public bool playStart = false;

    private AIBrain brain;
    private AIRewards rewards;

    private void Awake()
    {
        brain = GetComponent<AIBrain>();
        rewards = GetComponent<AIRewards>();
    }

    public void OnPlaySessionEnded()
    {
        playStart = false;
        // 1. 如果已经达到最大需求次数，强制离开
        if (currentNeedsCount >= maxNeedsCount)
        {
            brain.ChangeState(AIBrain.CustomerState.Leaving);
            return;
        }

        // 2. 命运的轮盘：抽概率决定是走是留
        float randomRoll = Random.Range(0f, 100f);

        if (randomRoll <= needProbability)
        {
            // --- 中标了！触发需求 ---
            int randomIndex = Random.Range(0, ValidNeeds.Length);
            currentNeed = ValidNeeds[randomIndex];

            // 初始化对应需求的特定表现
            if (currentNeed == AllNeeds.RepairPC)
            {
                // 顾客自己弄坏了电脑，主动通知电脑冒烟
                if (brain.currentPC != null)
                {
                    PCGetKicked pcCombat = brain.currentPC.GetComponent<PCGetKicked>();
                    if (pcCombat != null) pcCombat.BreakPC();
                }
            }
            else if (currentNeed == AllNeeds.UseWC)
            {
                // TODO: 开启寻路去厕所的协程...
            }
            else if (currentNeed == AllNeeds.Order)
            {
                // TODO: 头顶亮起食物气泡...
            }

            // 告诉大脑切入需求状态
            brain.ChangeState(AIBrain.CustomerState.HasNeed);

            Debug.Log($"[需求系统] 顾客 {gameObject.name} 触发了新需求: {currentNeed}");
        }
        else
        {
            // --- 没抽中，玩够了直接走 ---
            brain.ChangeState(AIBrain.CustomerState.Leaving);
        }
    }

    /// <summary>
    /// 提供给外部（比如送餐口、踢电脑脚）统一调用的方法
    /// 宣告该需求完美解决！
    /// </summary>
    public void FinishNeed()
    {
        currentNeedsCount++;
        currentNeed = AllNeeds.None;

        // 恢复玩游戏状态（只要目标时间不为0，AIBrain 会继续走进度条）
        brain.ChangeState(AIBrain.CustomerState.Playing);

        // 增加结账奖励
        rewards.IncreaseFinalRewards();
    }
}
