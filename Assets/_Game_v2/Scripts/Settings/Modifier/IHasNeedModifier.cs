using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IHasNeedModifier
{
    void ModifyNeeds(ref AIHasNeedsSettings aIHasNeedsSettings);
}
