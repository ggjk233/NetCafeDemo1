using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CharmKickModifier : MonoBehaviour, IAiUiModifier, IKickModifier
{
    public float recoveryTimeAmount = 0;
    public float patienceDecreaseOnKickAmount = 0;
    public GameObject loveFace;

    public void ModifyKick(ref AIGetKickedData currentSettings)
    {
        currentSettings.recoveryTime += recoveryTimeAmount;
        currentSettings.patienceDecreaseOnKick += patienceDecreaseOnKickAmount;
    }

    public void ModifyUI()
    {
        
    }
}
