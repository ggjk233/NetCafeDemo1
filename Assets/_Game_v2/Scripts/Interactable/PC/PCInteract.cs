using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PCInteract : MonoBehaviour, IInteractable
{
    private PCStation pcStation;

    [Header("音效设置")]
    [SerializeField] private AudioClip interactSuccessSound;
    [SerializeField] private AudioClip interactFailSound;

    private AudioClip _interactSound;
    public AudioClip interactSound => _interactSound;

    private void Awake()
    {
        pcStation = GetComponent<PCStation>();
        _interactSound = interactFailSound;
    }

    public void OnInteract(PlayerActionHandler player)
    {
        if (interactFailSound != null) _interactSound = interactFailSound; // 默认交互失败音效

        if (pcStation.isBroken)
        {
            BaseUIPanel qtePanel = UIManager.Instance.qtePanel;
            if (qtePanel != null)
            {
                // OpenPanel 会同步执行面板打开逻辑，所以要提前赋值
                qtePanel.currentPlayer = player;

                BaseUIPanel currentPanel = UIManager.Instance.OpenPanel(qtePanel);
                if (currentPanel != null)
                {
                    player.currentRepairingPC = pcStation;
                    if (interactSuccessSound != null)
                    {
                        _interactSound = interactSuccessSound;
                    }
                }
            }
            return; //电脑坏掉的情况
        }
        if (pcStation.currentCustomer != null || pcStation.isOccupied) return; //电脑被占用的情况
        if (player.currentFollower == null) return; //当前没有跟随者的情况

        TutorialText.Instance?.InteractPc();

        SeatCustomer(player);

        if (interactSuccessSound != null) _interactSound = interactSuccessSound;
    }

    private void SeatCustomer(PlayerActionHandler player)
    {
        // 1. 获取玩家手里的顾客
        AIBrain customer = player.currentFollower;

        // 2. 玩家手里清空，可以去接下一单了
        player.currentFollower = null;

        //// 3. 顾客开始在意电脑的状态，订阅事件
        pcStation.OnSeatUpdate += customer.IsSeatUpdate;
        pcStation.OnBrokenUpdate += customer.IsPCBroken;

        // 4. 顾客切换状态并寻路入座
        customer.currentPC = pcStation;
        customer.ChangeState(AIBrain.CustomerState.Playing);

        // 以下相关逻辑以及整合到了 AIBrain 的 ChangeState 方法中

        //// 5. 寻路特殊处理：距离设为0，强行靠近
        //if (customer.mover != null && customer.mover.agent != null)
        //{
        //    customer.mover.agent.stoppingDistance = 0f;
        //    customer.mover.SetTarget(pcStation.seatPoint);
        //}
    }
}
