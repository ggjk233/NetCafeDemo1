using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AIInteract : MonoBehaviour, IInteractable
{
    private AIBrain customer;
    private AIHasNeeds hasNeeds;

    public float stoppingDistance = 1.3f; // 顾客与玩家之间的停止距离

    [Header("音效设置")]
    [SerializeField] private AudioClip interactSuccessSound;
    [SerializeField] private AudioClip interactFailSound;

    private AudioClip _interactSound;
    public AudioClip interactSound => _interactSound;

    private void Awake()
    {
        customer = GetComponent<AIBrain>();
        hasNeeds = GetComponent<AIHasNeeds>();
    }

    public void OnInteract(PlayerActionHandler player)
    {
        if (interactFailSound != null) _interactSound = interactFailSound;

        if (customer.currentState == AIBrain.CustomerState.Stunned) return;

        TutorialText.Instance?.InteractCustomer();

        // 这个顾客正在排队或是正在等待引导，被交互后便会进入跟随状态
        if (customer.currentState == AIBrain.CustomerState.Queuing ||
            customer.currentState == AIBrain.CustomerState.WaitingForGuide)
        {
            Following(player);
        }

        // 当前顾客正在点餐
        if (customer.currentState == AIBrain.CustomerState.HasNeed ||
            hasNeeds.currentNeed == AIHasNeeds.AllNeeds.Order)
        {
            if (player.currentHeldItem == null ||
                player.currentHeldItem != hasNeeds.currentOrder ||
                hasNeeds.currentOrder == null) return;

            if (player.currentHeldItem != null && player.currentHeldItem == hasNeeds.currentOrder)
            {
                // 处理顾客收到正确物品的逻辑
                hasNeeds.FinishNeed();
                player.ChangeHeldItem(null); // 玩家手上物品清空
                if (interactSuccessSound != null) _interactSound = interactSuccessSound;
            }
        }
    }

    private void Following(PlayerActionHandler player)//用来处理跟随玩家时的所有逻辑
    {
        if (player.currentFollower == null)
        {
            if (interactSuccessSound != null) _interactSound = interactSuccessSound;

            // 玩家端的状态更新：把他记在小本子上，说明我正在带他
            player.currentFollower = customer;

            // 顾客端的状态更新：通知大脑，你现在进入跟随状态了
            customer.currentPlayer = player;
            customer.ChangeState(AIBrain.CustomerState.Following);

            // 寻路更新：告诉顾客的四肢，你的新目标是玩家
            if (customer.mover != null)
            {
                customer.mover.agent.stoppingDistance = stoppingDistance;
                customer.mover.SetTarget(player.transform);

                StartCoroutine(RotateToPlayer(player.transform));
            }
        }
        else
        {
            // 状态切换失败的相关逻辑
        }
    }
    private void Playing()
    {
        // 这里可以写顾客玩游戏的逻辑
    }

    private System.Collections.IEnumerator RotateToPlayer(Transform playerTransform)// 让顾客先转向玩家，然后再切换状态为跟随
    {
        // 先不要让他马上乱跑
        if (customer.mover != null && customer.mover.agent != null)
        {
            customer.mover.agent.isStopped = true;
        }

        // 1. 计算看向玩家的纯水平方向
        Vector3 lookDir = playerTransform.position - transform.position;
        lookDir.y = 0; // 抹平高度差，防止仰头或低头

        if (lookDir != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(lookDir);

            // 2. 平滑转身，直到几乎正对玩家
            while (Quaternion.Angle(transform.rotation, targetRotation) > 1f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 0.02f * customer.mover.rotateSpeed * Time.deltaTime);
                yield return null; // 等待下一帧
            }

            transform.rotation = targetRotation; // 强行对齐最后一丝误差
        }

        // 3. 可以稍微停顿一下，显得他听懂了指令 (0.2秒)
        //yield return new WaitForSeconds(0.2f);

        // 4. 正式切换状态为跟随，并恢复寻路
        customer.ChangeState(AIBrain.CustomerState.Following);
        if (customer.mover != null)
        {
            customer.mover.SetTarget(playerTransform);
            if (customer.mover.agent != null) customer.mover.agent.isStopped = false;
        }
    }
}
