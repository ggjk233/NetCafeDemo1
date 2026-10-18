using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ExitPoint : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        AIBrain aiBrain = other.GetComponentInParent<AIBrain>();

        if (aiBrain != null)
        {
            if (!aiBrain.alreadyLeaved)
            {
                aiBrain.IsLeave();
            }

            aiBrain.GetComponent<AIUIController>().CustomerLeave(); // 关闭 UI

            // 存入对象池
            PoolMgr.Instance.PushObj(other.gameObject);
        }

        ThiefBrain thiefBrain = other.GetComponentInParent<ThiefBrain>();

        if (thiefBrain != null)
        {
            thiefBrain.GetComponent<ThiefUIController>().ThiefLeave(); // 关闭 UI

            // 存入对象池
            PoolMgr.Instance.PushObj(other.gameObject);
        }
    }
}
