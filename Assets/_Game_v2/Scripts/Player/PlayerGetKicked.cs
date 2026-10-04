using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerGetKicked : MonoBehaviour, IKickable
{
    void IKickable.GetKicked(Vector3 kickDir, float force)
    {
        throw new System.NotImplementedException();
    }
}
