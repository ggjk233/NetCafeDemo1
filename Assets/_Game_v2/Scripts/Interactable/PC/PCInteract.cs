using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PCInteract : MonoBehaviour, IInteractable
{
    private PCStation pcStation;

    private void Awake()
    {
        pcStation = GetComponent<PCStation>();
    }

    public void OnInteract(PlayerActionHandler player)
    {
        if (pcStation.currentCustomer != null || pcStation.isOccupied) return; //电脑被占用的情况
        if (player.currentFollower == null) return; //当前没有跟随者的情况

        SeatCustomer(player);
    }

    private void SeatCustomer(PlayerActionHandler player)
    {
        // 1. 获取玩家手里的顾客
        AIBrain customer = player.currentFollower;

        // 2. 玩家手里清空，可以去接下一单了
        player.currentFollower = null;

        // 3. 电脑锁住机子，登记身份
        pcStation.isOccupied = true;
        pcStation.currentCustomer = customer;

        // 4. 顾客切换状态并寻路入座
        customer.currentPC = pcStation;
        customer.ChangeState(AIBrain.CustomerState.Playing);

        // 5. 寻路特殊处理：距离设为0，强行靠近
        if (customer.mover != null && customer.mover.agent != null)
        {
            customer.mover.agent.stoppingDistance = 0f;
            customer.mover.SetTarget(pcStation.seatPoint);
        }
    }
}
