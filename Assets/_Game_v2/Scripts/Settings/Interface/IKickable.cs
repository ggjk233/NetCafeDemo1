using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IKickable
{
    void GetKicked(Vector3 kickDir, float force);// 受击方法，任何物体都可以调用它来让这个对象被踢飞
}
