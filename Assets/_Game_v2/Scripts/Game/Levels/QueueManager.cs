using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static AIBrain;

public class QueueManager : MonoBehaviour
{
    private static QueueManager instance;
    public static QueueManager Instance => instance;

    // 账本：记录所有正在排队的顾客
    private List<AIBrain> queueList = new List<AIBrain>();

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            instance = this;
        }
    }

    // 功能 1：加人
    public void JoinQueue(AIBrain customer)
    {
        if (!queueList.Contains(customer))
        {
            queueList.Add(customer);
            UpdateQueueTargets(); // 只要有变动，立刻全体更新
        }
    }

    // 功能 2：删人
    public void RemoveFromQueue(AIBrain customer)
    {
        if (queueList.Contains(customer))
        {
            queueList.Remove(customer);
            UpdateQueueTargets(); // 只要有变动，立刻全体更新
        }
    }

    // 功能 3：全体重新洗牌（核心）
    private void UpdateQueueTargets()
    {
        for (int i = 0; i < queueList.Count; i++)
        {
            if (i == 0)
            {
                // 第一个人（队首），目标就是 QueueManager 自己所在的前台位置
                queueList[i].mover.SetTarget(this.transform);
            }
            else
            {
                // 后面的人，目标永远是自己名单上的前一个人
                queueList[i].mover.SetTarget(queueList[i - 1].transform);
            }
        }
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }
}