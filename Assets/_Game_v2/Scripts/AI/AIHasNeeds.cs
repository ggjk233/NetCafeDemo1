using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static AIHasNeeds;

[System.Serializable]
public struct AIHasNeedsSettings
{
    public List<AIHasNeeds.AllNeeds> ValidNeeds;
    public float minPlayTime;
    public float maxPlayTime;
    public int maxNeedsCount;
    public float needProbability;
}

public class AIHasNeeds : MonoBehaviour
{
    public enum AllNeeds
    {
        None,
        RepairPC,// 修电脑
        UseWC,// 上厕所
        Order,// 点餐
    }

    [SerializeField] private AIHasNeedsSettings baseSettings;
    private AIHasNeedsSettings currentSettings;

    public List<AllNeeds> ValidNeeds = new List<AllNeeds>();

    [Header("上机需求设置")]
    public float minPlayTime = 15f;
    public float maxPlayTime = 30f;

    //[Header("点餐需求设置")]
    //public MenuDatabase menu;// 可以点的菜单

    [Header("需求相关设置")]
    public int maxNeedsCount = 3; // 最多可以触发几次需求
    [Tooltip("一轮游戏结束后，触发新需求的概率 (0-100)")]
    [Range(0, 100)]
    public float needProbability = 75f;

    [Header("当前状态监控")]
    public AllNeeds currentNeed = AllNeeds.None; // 当前触发的需求

    [Header("特殊需求图标")]
    public Sprite fixIcon; // 修电脑图标

    [HideInInspector] public int currentNeedsCount = 0; // 当前已经触发了多少次需求
    [HideInInspector] public float currentPlayTimer = 0f;
    [HideInInspector] public float targetPlayTime = 0f;
    [HideInInspector] public bool playStart = false;

    public ItemData currentOrder; // 当前点餐需求的订单数据
    public Sprite currentNeedIcon;

    private AIBrain brain;
    private AIRewards rewards;
    private AIUIController uiController;

    private void Awake()
    {
        brain = GetComponent<AIBrain>();
        rewards = GetComponent<AIRewards>();
        uiController = GetComponent<AIUIController>();

        currentSettings = baseSettings;
        InitToSettings();
    }

    private void InitToSettings()
    {
        ValidNeeds = currentSettings.ValidNeeds;
        minPlayTime = currentSettings.minPlayTime;
        maxPlayTime = currentSettings.maxPlayTime;
        maxNeedsCount = currentSettings.maxNeedsCount;
        needProbability = currentSettings.needProbability;
}

    public void OnPlaySessionEnded()
    {
        playStart = false;

        currentSettings = baseSettings;
        IHasNeedModifier[] modifiers = GetComponents<IHasNeedModifier>();
        foreach (IHasNeedModifier modifier in modifiers)
        {
            modifier.ModifyNeeds(ref currentSettings);
        }
        InitToSettings();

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
            int randomIndex = Random.Range(0, ValidNeeds.Count);
            currentNeed = ValidNeeds[randomIndex];

            // 初始化对应需求的特定表现
            if (currentNeed == AllNeeds.RepairPC)
            {
                // 顾客自己弄坏了电脑，主动通知电脑冒烟
                if (brain.currentPC != null)
                {
                    PCGetKicked pcCombat = brain.currentPC.GetComponent<PCGetKicked>();
                    if (pcCombat != null) pcCombat.BreakPC();
                    currentNeedIcon = fixIcon;
                }
            }
            else if (currentNeed == AllNeeds.UseWC)
            {
                // TODO: 开启寻路去厕所的协程...
            }
            else if (currentNeed == AllNeeds.Order)
            {
                List<ItemData> availableItems = LevelManager.Instance.GetCurrentAvailableItems();
                int randomOrderIndex = Random.Range(0, availableItems.Count);

                currentOrder = availableItems[randomOrderIndex]; 
                currentNeedIcon = currentOrder.icon;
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
        if (currentNeed == AllNeeds.None) return;

        // 点餐需求
        if (currentNeed == AllNeeds.Order)
        {
            rewards.SpawnRewards(currentOrder.price);
        }

        ResetState();
    }

    public void FinishNeed(int amount)
    {
        if (TutorialText.Instance != null && TutorialText.Instance.npc2spawned) TutorialText.Instance?.NpcNeedFinish();

        if (currentNeed == AllNeeds.None) return;

        if (currentNeed == AllNeeds.RepairPC)
        {
            rewards.SpawnRewards(amount);
        }

        ResetState();
    }

    private void ResetState()
    {
        // 恢复需求状态
        currentOrder = null;
        currentNeedIcon = null;
        currentNeedsCount++;
        currentNeed = AllNeeds.None;

        // 恢复玩游戏状态（只要目标时间不为0，AIBrain 会继续走进度条）
        brain.ChangeState(AIBrain.CustomerState.Playing);

        // 增加结账奖励
        rewards.IncreaseFinalRewards();
    }

    public Sprite GetCurrentNeedIcon()
    {
        return currentNeedIcon;
    }
}
