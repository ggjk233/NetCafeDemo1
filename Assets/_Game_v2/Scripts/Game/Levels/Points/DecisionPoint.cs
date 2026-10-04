using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DecisionPoint : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        AIBrain aiBrain = other.GetComponentInParent<AIBrain>();

        if (aiBrain != null)
        {
            if (aiBrain.currentState == AIBrain.CustomerState.Leaving
             || aiBrain.stateBeforeStun == AIBrain.CustomerState.Leaving)
            {
                // 此时经过门前判定点的顾客是离开状态的
                aiBrain.IsLeave();
            }
        }
    }
}
