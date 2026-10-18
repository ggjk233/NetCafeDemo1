using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IPatienceModifier
{
    void ModifyPatience(ref AIPatienceData aIPatienceData);
}
