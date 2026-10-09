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
        WaitingForGuide, // 2 => 跟随状态下，玩家主动踢开客人后带领新的客人后进入
        WaitingForPC, // 3、4 => 锁定电脑期间，如果离开时电脑被其他客人占用后进入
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
    private AIParticlesController aiParticles;

    [Header("出口位置")]
    public Transform exitPoint;

    [Header("绑定目标")]
    public PCStation currentPC; // 记录自己正在用哪台电脑，走的时候好把它清空
    public PlayerActionHandler currentPlayer; // 记录自己正在跟随哪位玩家，方便被踢飞时清空

    public bool alreadyLeaved = false; // 保护性判断，防止重复调用离开逻辑

    private void Awake()
    {
        mover = GetComponent<AIMover>();
        animator = GetComponent<Animator>();
        aiHasNeeds = GetComponent<AIHasNeeds>();
        uiController = GetComponent<AIUIController>();
        aiPatience = GetComponent<AIPatience>();
        aiRewards = GetComponent<AIRewards>();
        aiParticles = GetComponent<AIParticlesController>();
    }

    public void Initialized(Transform exitPoint, Transform targetPosition)
    {
        this.exitPoint = exitPoint;
        this.mover.target = targetPosition;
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
            if (currentPC != null) // 被踢飞前如果占有电脑，则电脑单方面断掉与顾客的绑定
            {
                currentPC.VacateSeat();
                // currentPC.visualEffect.SetActive(false);
            }

            stateBeforeStun = currentState; // 记录切换前的状态

            uiController.ChangeState(AIUIState.None); // 当前状态切换为眩晕时，不显示状态图标
            uiController.TriggerEmotion(AIUIEmotion.Kicked);

            if (aiPatience.currentPatience <= 0)
            {
                stateBeforeStun = CustomerState.Leaving; // 起身时如果耐心值已经归零，直接切换为离开状态
            }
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
            // 进入状态的时候判断一次，此时的玩家是否正被其他顾客跟随，如果是，则切换为等待状态
            if (currentPlayer != null && currentPlayer.currentFollower != null && currentPlayer.currentFollower != this)
            {
                ChangeState(CustomerState.WaitingForGuide);
                return;
            }

            // 进入状态的时候判断一次，此时的玩家是否正被其他顾客跟随，如果不是，则绑定当前玩家
            else if (currentPlayer != null && currentPlayer.currentFollower == null)
            {
                currentPlayer.currentFollower = this;
            }

            uiController.ChangeState(AIUIState.Following); // 切换 UI 状态为“跟随中”
        }// 跟随状态：将其目标设置为玩家
        else if (currentState == CustomerState.Playing)
        {
            // 准备玩之前，先判断当前的电脑是否被占用，如果是，则切换到等待状态
            if (currentPC.isOccupied && currentPC.currentCustomer != this)
            {
                ChangeState(CustomerState.WaitingForPC);
                return;
            }
            // 准备玩之前，先判断当前的电脑是否损坏，如果是，则切换到等待修理状态
            if (currentPC.isBroken)
            {
                ChangeState(CustomerState.WaitingForRepair);
                return;
            }

            // 刚坐下开始玩，重置计时器，随机抽取这一局要玩多久
            if (!aiHasNeeds.playStart) // 还没开始玩或早已在玩了，就不再重新抽取
            {
                aiHasNeeds.currentPlayTimer = 0f;
                aiHasNeeds.targetPlayTime = Random.Range(aiHasNeeds.minPlayTime, aiHasNeeds.maxPlayTime);
                aiHasNeeds.playStart = true;
                Debug.Log($"顾客开始上机，本轮预计游玩时间：{aiHasNeeds.targetPlayTime} 秒");
            }

            uiController.ChangeState(AIUIState.Playing); // 切换 UI 状态为“玩游戏中”

            //切换到玩游戏状态时，强行把寻路代理的目标设置为电脑的坐标
            if (mover != null && mover.agent != null)
            {
                mover.agent.stoppingDistance = 0f;
                mover.SetTarget(currentPC.seatPoint);
            }

            // 【核心修复】：判断是“大老远走过来”还是“原地恢复状态”
            // 如果离电脑足够近（比如距离小于 1.5f），说明他已经在椅子边上了，直接强行坐下！
            //if (currentPC != null && Vector3.Distance(transform.position, currentPC.transform.position) < 1.2f)
            //{
            //    // 恢复动画
            //    Animator anim = GetComponent<Animator>();
            //    if (anim != null) anim.SetBool("ai_play", true);
            //}
        }// 游戏状态：为其分配游戏时间，如果已经有了则不再分配
        else if (currentState == CustomerState.Leaving)
        {

            if (animator != null && animator.GetBool("ai_play")) 
            {
                StandUp(); // 先站起来，恢复寻路和物理属性
            }

            // 开始最终结账
            if (aiPatience.currentPatience != 0 && !aiRewards.rewardsSpawned)
            {
                aiRewards.SpawnRewards(aiRewards.GetTotalCoinCount());

                aiParticles.PlayParticle(AIParticleType.Like);
            }
            else if (aiPatience.currentPatience == 0)
            {
                aiParticles.PlayParticle(AIParticleType.Dislike);

                uiController.TriggerEmotion(AIUIEmotion.AngryLeave);

                Debug.Log("顾客耐心值归零，未结账离开！");
            }

            // 保护性判断
            if (currentPC != null)
            {
                if (currentPC.isOccupied && currentPC.currentCustomer == this) currentPC.VacateSeat();
                currentPC.visualEffect.SetActive(false); // 关闭电脑的特效
                currentPC.OnSeatUpdate -= this.IsSeatUpdate; // 解除事件订阅
                currentPC.OnBrokenUpdate -= this.IsPCBroken; // 解除事件订阅
                currentPC = null; // 抹除记录
            }
            if (currentPlayer != null && currentPlayer.currentFollower == this)
            {
                currentPlayer.currentFollower = null;
            }

            // 3. 将 mover 的目标设置为大门口！
            if (mover != null && mover.agent != null)
            {
                mover.agent.stoppingDistance = 0f;
                mover.SetTarget(exitPoint);
            }

            uiController.ChangeState(AIUIState.Leaving); // 切换 UI 状态为“离开中”
        }// 离开状态：为其定位出入口
        else if (currentState == CustomerState.HasNeed)
        {
            if (aiHasNeeds.currentNeed == AIHasNeeds.AllNeeds.RepairPC && !currentPC.isBroken)
            {
                // 适用于修电脑需求下被踢飞的期间，电脑被修好的情况
                aiHasNeeds.FinishNeed();
                return;
            }

            if (aiHasNeeds.currentNeed == AIHasNeeds.AllNeeds.Order)
            {
                uiController.ChangeState(AIUIState.Ordering);
                return;
            }
        }// 需求状态：这里负责处理一些特殊边角情况
        else if (currentState == CustomerState.WaitingForRepair)
        {
            if (currentState == CustomerState.HasNeed && aiHasNeeds.currentNeed == AIHasNeeds.AllNeeds.Order)
            {
                return; // 如果顾客的需求是点餐，则不受电脑损坏影响，继续等待玩家带领
            }

            // 寻路处理：开始靠近电脑，同时保留一点距离
            if (mover != null && mover.agent != null)
            {
                mover.agent.stoppingDistance = 1f;
                mover.SetTarget(currentPC.seatPoint);
            }

            uiController.ChangeState(AIUIState.WaitingForRepair);
        }// 进入等待修理状态时发现电脑已经修好则直接开始玩
        else if (currentState == CustomerState.WaitingForPC)
        {
            // 寻路处理：开始靠近电脑，同时保留一点距离
            if (mover != null && mover.agent != null)
            {
                mover.agent.stoppingDistance = 1f;
                mover.SetTarget(currentPC.seatPoint);
            }

            uiController.ChangeState(AIUIState.WaitingForPC);
        }// 等待目前的电脑腾出空位
        else if (currentState == CustomerState.WaitingForGuide)// 站在原地等待认领
        {
            if (mover != null && mover.agent != null)
            {
                mover.SetTarget(null);
            }

            uiController.ChangeState(AIUIState.WaitingForGuide);
        }

        // 5. 其他脚本联动
        AIPatience patience = GetComponent<AIPatience>();
        if (patience != null) patience.ResetStateStayTimer(); // 状态一旦改变，脾气就重置，重新给 X 秒宽容期
    }

    public void IsSeatUpdate(AIBrain customer)
    {
        // 如果占用电脑的顾客是自己，则不做任何处理
        if (customer != null && customer == this) return;

        // 倒地时不接收电脑占用状态的更新，等起身后再判断
        if (currentState == CustomerState.Stunned) return;

        if (customer == null && currentState == CustomerState.WaitingForPC)
        {
            // 电脑空出来了，切换回去玩游戏
            ChangeState(CustomerState.Playing); 
        }
        else if (customer != null && customer != this)
        {
            // 电脑被其他顾客占用，开始等待
            ChangeState(CustomerState.WaitingForPC);
        }
    }

    public void IsPCBroken(bool isBroken)
    {
        if (isBroken)
        {
            // 无论当前状态如何，都尝试让顾客站起来（如果他在播放动画）
            if (animator != null && animator.GetBool("ai_play"))
            {
                StandUp(); // 先站起来，恢复寻路和物理属性
            }
            // 切换到等待修理状态（如果已经是该状态，ChangeState 会直接返回）
            ChangeState(CustomerState.WaitingForRepair);
        }
        else if (!isBroken && currentState == CustomerState.WaitingForRepair)
        {
            ChangeState(CustomerState.Playing);
        }
    }

    private void StandUp()
    {
        // 1. 恢复寻路代理的控制权（如果之前被椅子强行关闭了）
        if (mover != null && mover.agent != null) mover.agent.enabled = true;

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = false; // 恢复物理碰撞属性

        // 2. 解除动画
        if (animator != null) animator.SetBool("ai_play", false);
    }

    public void OnDestroy()
    {
        if (currentPC != null)
        {
            currentPC.OnSeatUpdate -= this.IsSeatUpdate; // 解除事件订阅
            currentPC.OnBrokenUpdate -= this.IsPCBroken; // 解除事件订阅
        }
    }

    public void IsLeave()
    {
        if (alreadyLeaved) return;
        alreadyLeaved = true;

        // 通知管理器，场中减少一名顾客
        Spawner.Instance.CustomerIsLeave();

        // uiController.CustomerLeave(); // 关闭 UI

        // 存入对象池
        // PoolMgr.Instance.PushObj(this.gameObject);
    }
}
