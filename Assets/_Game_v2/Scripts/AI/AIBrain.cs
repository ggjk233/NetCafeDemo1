using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class AIBrain : MonoBehaviour
{
    public enum CustomerState
    {
        Queuing,    // 1. 进门排队
        Following,  // 2. 跟随玩家
        Playing,    // 3. 上机玩游戏
        HasNeed,    // 4. 产生需求 (暂搁置)
        Leaving,    // 5. 结账离开
        Stunned,     // 6. 挨揍硬直

        WaitingForRepair, // 3 => 玩游戏期间可能会产生的特殊状态，当电脑被主动损坏后进入
    }

    [Header("状态监控")]
    public CustomerState currentState = CustomerState.Queuing;
    public CustomerState stateBeforeStun; // 小本子：记下状态切换前在干嘛

    [Header("四肢引用")]
    public AIMover mover;
    private Animator animator;
    private AIHasNeeds aiHasNeeds;
    private AIUIController uiController;
    private AIPatience aiPatience;
    private AIRewards aiRewards;

    [Header("出口位置")]
    public Transform exitPoint;

    [HideInInspector]
    public PCStation currentPC; // 记录自己正在用哪台电脑，走的时候好把它清空

    private void Awake()
    {
        mover = GetComponent<AIMover>();
        animator = GetComponent<Animator>();
        aiHasNeeds = GetComponent<AIHasNeeds>();
        uiController = GetComponent<AIUIController>();
        aiPatience = GetComponent<AIPatience>();
        aiRewards = GetComponent<AIRewards>();
    }

    private void OnEnable()
    {
        ChangeState(CustomerState.Queuing); // 每次启用时，默认进入排队状态
        QueueManager.Instance.JoinQueue(this);
    }

    private void Update()
    {
        // 2. 状态机的核心：Switch 相当于一个极其干净的目录
        switch (currentState)
        {
            case CustomerState.Queuing:
                // 排队的逻辑（比如检查吧台坐标）
                break;

            case CustomerState.Following:
                // 实时把玩家的坐标给 AIMover
                break;

            case CustomerState.Playing:
                // 上机计时器跑动
                if(animator.GetBool("ai_play") && !currentPC.isBroken)
                {
                    aiHasNeeds.currentPlayTimer += Time.deltaTime;
                    if (aiHasNeeds.currentPlayTimer >= aiHasNeeds.targetPlayTime)
                    {
                        // 计时结束，进行一轮“需求 or 离开”的随机判定
                        aiHasNeeds.OnPlaySessionEnded();
                    }
                }
                break;

            case CustomerState.HasNeed:
                // 头顶冒个气泡啥的
                break;

            case CustomerState.Leaving:
                // 走向大门，到达后 Destroy
                break;

            case CustomerState.Stunned:
                // 挨揍期间，大脑宕机，什么都不做，纯靠物理引擎在地上滚
                break;
        }
    }

    // 统管一切状态切换的关口
    public void ChangeState(CustomerState newState)
    {
        // 1. 如果状态没变，什么都不做
        if (currentState == newState) return;

        // 2. 旧状态的退出逻辑
        if (currentState == CustomerState.Queuing)
        {
            QueueManager.Instance.RemoveFromQueue(this);
        }// 退出前如果是排队状态：踢出队列管理器
        else if (currentState == CustomerState.Playing)
        {
            //if (animator.GetBool("ai_play")) animator.SetBool("ai_play", false); // 退出玩游戏状态时，关闭动画

            if (newState == CustomerState.Leaving)// 说明此时顾客玩完准备离开了
            {
                if (currentPC == null) return;// 保护性判断，防止空引用
                currentPC.isOccupied = false;
                currentPC.currentCustomer = null;
                
                currentPC.visualEffect.SetActive(false); // 关闭电脑的特效
                currentPC = null; // 抹除记录

                uiController.TriggerEmotion(AIUIEmotion.PlayComplete); // 播放“玩完了”的表情
            }
        }// 退出前如果是游戏状态：关掉游戏动画，然后具体判断
        else if (currentState == CustomerState.HasNeed) 
        {
            
        }

        // 3. 切换状态
        if (newState == CustomerState.Stunned)
        {
            if (animator.GetBool("ai_play")) animator.SetBool("ai_play", false);

            stateBeforeStun = currentState; // 记录切换前的状态
            uiController.TriggerEmotion(AIUIEmotion.Kicked);
        }
        else stateBeforeStun = newState;// 如果在眩晕时切换了状态，记得把恢复后的状态也设定为新的状态
        currentState = newState;

        // 4. 新状态的进入逻辑
        if (currentState == CustomerState.Queuing)
        {
            QueueManager.Instance.JoinQueue(this);
        }// 排队状态：将其加入队列管理器中
        else if (currentState == CustomerState.Following)
        {
            uiController.ChangeState(AIUIState.Following); // 切换 UI 状态为“跟随中”
        }// 跟随状态：将其目标设置为玩家
        else if (currentState == CustomerState.Playing)
        {
            // 刚坐下开始玩，重置计时器，随机抽取这一局要玩多久
            if (!aiHasNeeds.playStart) // 还没开始玩或早已在玩了，就不再重新抽取
            {
                aiHasNeeds.currentPlayTimer = 0f;
                aiHasNeeds.targetPlayTime = Random.Range(aiHasNeeds.minPlayTime, aiHasNeeds.maxPlayTime);
                aiHasNeeds.playStart = true;
                Debug.Log($"顾客开始上机，本轮预计游玩时间：{aiHasNeeds.targetPlayTime} 秒");
            }

            if (currentPC.isBroken)// 在切换进玩游戏状态时
            {
                ChangeState(CustomerState.WaitingForRepair);
                return;
            }

            uiController.ChangeState(AIUIState.Playing); // 切换 UI 状态为“玩游戏中”

            // 【核心修复】：判断是“大老远走过来”还是“原地恢复状态”
            // 如果离电脑足够近（比如距离小于 1.5f），说明他已经在椅子边上了，直接强行坐下！
            if (currentPC != null && Vector3.Distance(transform.position, currentPC.transform.position) < 1.2f)
            {
                // 恢复动画
                Animator anim = GetComponent<Animator>();
                if (anim != null) anim.SetBool("ai_play", true);

                // （可选）如果想让他坐得更端正，可以直接在这里再调用一次位置微调
                // transform.position = currentPC.seatPoint.position + currentPC.sitOffset;
                // transform.rotation = currentPC.lookTarget.rotation;
            }
        }// 游戏状态：为其分配游戏时间，如果已经有了则不再分配
        else if (currentState == CustomerState.Leaving)
        {
            // 开始最终结账
            if (aiPatience.currentPatience != 0) aiRewards.SpawnRewards();

            Debug.Log("顾客结账离开！");
            // 1. 恢复寻路代理的控制权（如果之前被椅子强行关闭了）
            if (mover != null && mover.agent != null) mover.agent.enabled = true;

            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = false; // 恢复物理碰撞属性

            // 2. 解除动画
            Animator anim = GetComponent<Animator>();
            if (anim != null) anim.SetBool("ai_play", false);

            // 3. 将 mover 的目标设置为大门口！
            mover.SetTarget(exitPoint);
            uiController.ChangeState(AIUIState.Leaving); // 切换 UI 状态为“离开中”
        }// 离开状态：为其定位出入口
        else if (currentState == CustomerState.HasNeed) 
        {
            if (aiHasNeeds.currentNeed == AIHasNeeds.AllNeeds.RepairPC && !currentPC.isBroken)
            {
                // 适用于修电脑需求下被踢飞的期间，电脑被修好的情况
                aiHasNeeds.FinishNeed();
            }
        }// 需求状态：这里负责处理一些特殊边角情况
        else if (currentState == CustomerState.WaitingForRepair)
        {
            if (!currentPC.isBroken)// 若电脑已经好了，切换回去
            {
                ChangeState(CustomerState.Playing);
                return;
            }
            uiController.ChangeState(AIUIState.WaitingForRepair);
        }// 进入等待修理状态时发现电脑已经修好则直接开始玩

        // 5. 其他脚本联动
        AIPatience patience = GetComponent<AIPatience>();
        if (patience != null) patience.ResetStateStayTimer(); // 状态一旦改变，脾气就重置，重新给 X 秒宽容期
    }

    public void OnCompleted()
    {
        // 完成一些事件后的相应奖励
    }
}
