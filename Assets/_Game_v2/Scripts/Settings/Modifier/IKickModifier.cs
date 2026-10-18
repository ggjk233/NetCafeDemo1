using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IKickModifier
{
    void ModifyKick(ref AIGetKickedData data);
}
