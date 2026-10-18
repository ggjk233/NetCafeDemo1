using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TutorialNeedsModifier : MonoBehaviour, IHasNeedModifier
{
    private bool hasShowed = false;

    private void Start()
    {
        if (TutorialText.Instance.npc1Leave)
        {
            TutorialText.Instance.Npc2Spawned();
        }
    }

    public void ModifyNeeds(ref AIHasNeedsSettings settings)
    {
        if (hasShowed) return;

        if (!TutorialText.Instance.Npc1HasNeed)
        {
            settings.ValidNeeds = new List<AIHasNeeds.AllNeeds>()
            {
                AIHasNeeds.AllNeeds.Order
            };
            hasShowed = true;
            TutorialText.Instance.NpcHasNeed();
        }
        else if (TutorialText.Instance.npc1Leave)
        {
            settings.ValidNeeds = new List<AIHasNeeds.AllNeeds>()
            {
                AIHasNeeds.AllNeeds.RepairPC
            };
            hasShowed = true;
            TutorialText.Instance.NpcHasNeed();
        }
        
    }
}
