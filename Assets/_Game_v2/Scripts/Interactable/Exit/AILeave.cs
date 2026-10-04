using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AILeave : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        AIBrain aiBrain = other.GetComponent<AIBrain>();

        if (aiBrain == null) return;

        if (aiBrain.currentState == AIBrain.CustomerState.Leaving)
        {
            aiBrain.IsLeave();
        }
    }
}
